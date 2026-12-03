using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.MountTravel
{
    public sealed class MountTravelSystem : IMountTravel
    {
        public const int SectionVersion = 1;
        private readonly IMountWorld world;
        private readonly IAgentFooting footing;
        private readonly IActionParticipation participation;
        private readonly Dictionary<SubjectRef, MountEntry> horses = new();
        private readonly Dictionary<string, MountEntry> riders = new(StringComparer.Ordinal);
        private readonly Dictionary<ActionExecutionId, MountOrderReceipt> orders = new();

        public event Action<SeatChanged> SeatCommitted;
        public event Action<SubjectRef, MountTravelStop, long> TravelStopped;

        public MountTravelSystem(IMountWorld world, IAgentFooting footing, IActionParticipation participation,
            Func<string, MountDefinition> definitions, IEnumerable<MountState> states,
            IEnumerable<MountOrderReceipt> receipts = null)
        {
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            this.footing = footing ?? throw new ArgumentNullException(nameof(footing));
            this.participation = participation ?? throw new ArgumentNullException(nameof(participation));
            var cargo = new HashSet<string>(StringComparer.Ordinal);
            var instances = new HashSet<string>(StringComparer.Ordinal);
            foreach (var state in states)
            {
                var def = definitions(state.DefinitionId);
                if (def == null || def.Id != state.DefinitionId || !ValidAgent(state.Horse) ||
                    !instances.Add(state.Horse.InstanceId) || string.IsNullOrWhiteSpace(state.CargoContainerId) ||
                    !cargo.Add(state.CargoContainerId) || state.Tick < 0 || state.SeatRevision < 0 ||
                    !(state.Stamina >= 0 && state.Stamina <= 1) || !(state.Alarm >= 0 && state.Alarm <= 1) ||
                    !(state.FleeRemaining >= 0 && state.FleeRemaining <= def.FleeMetres) ||
                    state.Gait != null && def.IndexOf(state.Gait) < 0 ||
                    state.Waypoint is { } goal && (!state.Rider.HasValue || state.Frightened || !ValidPoint(goal)) ||
                    state.AlarmOrigin is { } origin && !ValidPoint(origin) ||
                    state.Rider is { } rider && (!ValidAgent(rider) || state.SeatRevision == 0) ||
                    state.PendingRelease is { } pending && (!state.Rider.HasValue || !ValidExecution(pending) ||
                        state.Waypoint.HasValue) ||
                    state.PendingRelease.HasValue != state.PendingOrigin.HasValue ||
                    state.PendingOrigin is { } placement && !ValidPoint(placement) ||
                    state.CalmSince < -1 || state.CalmSince > state.Tick || state.BlockedSince < -1 ||
                    state.BlockedSince > state.Tick || state.LastAlarmTick < -1 ||
                    state.LastAlarmTick > state.AlarmExpires)
                    throw new ArgumentException("Invalid mount state.");

                var entry = new MountEntry
                {
                    State = state,
                    Definition = def,
                    Phase = state.PendingRelease.HasValue ? SeatPhase.Dismounting :
                        state.Rider.HasValue ? SeatPhase.Seated : SeatPhase.OnFoot,
                    RevalidateWaypoint = state.Waypoint.HasValue
                };
                horses.Add(state.Horse, entry);
                if (state.Rider.HasValue && !riders.TryAdd(state.Rider.Value.InstanceId, entry))
                    throw new ArgumentException("Rider occupies multiple seats.");
            }
            foreach (var id in instances)
                if (riders.ContainsKey(id)) throw new ArgumentException("A registered mount cannot also occupy a seat.");

            if (receipts == null) return;
            foreach (var receipt in receipts)
            {
                if (!horses.TryGetValue(receipt.Horse, out var entry) ||
                    !ValidOrder(receipt) || receipt.Tick > entry.State.Tick || !orders.TryAdd(receipt.Execution, receipt))
                    throw new ArgumentException("Invalid mount order receipt.");
            }
        }

        public static MountTravelSystem Restore(IMountWorld world, IAgentFooting footing, IActionParticipation participation,
            Func<string, MountDefinition> definitions, MountTravelSection section)
        {
            if (section?.Version != SectionVersion || section.States == null || section.Orders == null)
                throw new ArgumentException("Unsupported or incomplete mount travel section.", nameof(section));
            return new MountTravelSystem(world, footing, participation, definitions, section.States, section.Orders);
        }

        public MountTravelSection Capture()
        {
            var states = new MountState[horses.Count];
            int index = 0;
            foreach (var entry in horses.Values) states[index++] = entry.State;
            Array.Sort(states, (a, b) => StringComparer.Ordinal.Compare(a.Horse.InstanceId, b.Horse.InstanceId));
            var receipts = new MountOrderReceipt[orders.Count];
            orders.Values.CopyTo(receipts, 0);
            return new MountTravelSection(SectionVersion, states, receipts);
        }

        public bool TryRead(in SubjectRef horse, out (SeatPhase phase, AgentId rider, string seatId, long seatRevision,
            string gaitId, float stamina01, bool autoTravel) state)
        {
            state = default;
            if (!horses.TryGetValue(horse, out var entry)) return false;
            var current = entry.State;
            state = (entry.Phase, current.Rider is { } rider ? new AgentId(rider.InstanceId) : default,
                entry.Definition.SeatId, current.SeatRevision, current.Gait, current.Stamina,
                current.Waypoint.HasValue && !entry.RevalidateWaypoint);
            return true;
        }

        public bool TryOrder(in ActionExecutionId execution, in SubjectRef horse, long tick, RideOrder order,
            AgentWorldPoint? waypoint)
        {
            var receipt = new MountOrderReceipt(execution, horse, tick, order, waypoint);
            if (orders.TryGetValue(execution, out var saved)) return saved.Matches(receipt);
            if (!ValidOrder(receipt) || !horses.TryGetValue(horse, out var entry) ||
                tick < entry.State.Tick || tick - entry.State.Tick > 1 || entry.State.PendingRelease.HasValue ||
                !world.TryReadHorse(horse, entry.State.Rider, out var frame) || !frame.Living || !frame.SeatUsable ||
                !world.TryReadRider(execution.Driver, out _, out bool alive) || !alive)
                return false;

            if (order == RideOrder.Mount)
            {
                if (entry.Phase != SeatPhase.OnFoot || riders.ContainsKey(execution.Driver.InstanceId) ||
                    IsRegisteredHorse(execution.Driver.InstanceId) || entry.State.Frightened ||
                    frame.Speed > entry.Definition.MountHorseMaxSpeed ||
                    !BeginPair(entry, receipt, SeatPhase.Approaching))
                    return false;
                riders.Add(execution.Driver.InstanceId, entry);
            }
            else
            {
                if (entry.Phase != SeatPhase.Seated || !Nullable.Equals(entry.State.Rider, execution.Driver)) return false;
                if (order == RideOrder.Dismount && !BeginPair(entry, receipt, SeatPhase.Dismounting)) return false;
                if (order == RideOrder.StartWaypoint && entry.State.Frightened) return false;
                SetWaypoint(entry, order == RideOrder.StartWaypoint ? waypoint : null);
            }

            orders.Add(execution, receipt);
            return true;
        }

        public void Steer(in SubjectRef rider, Vector2 move, string requestedGaitId, long tick)
        {
            if (!riders.TryGetValue(rider.InstanceId ?? string.Empty, out var entry) ||
                entry.Phase != SeatPhase.Seated || !Nullable.Equals(entry.State.Rider, rider) ||
                tick <= entry.State.Tick || tick < entry.InputTick || !float.IsFinite(move.x) || !float.IsFinite(move.y))
                return;
            entry.InputTick = tick;
            entry.Input = Vector2.ClampMagnitude(move, 1);
            entry.RequestedGait = requestedGaitId;
        }

        public bool ObserveAlarm(in SubjectRef horse, in SubjectRef observer, in AgentEvidence evidence, long tick)
        {
            if (!horse.Equals(observer) || !horses.TryGetValue(horse, out var entry) ||
                evidence.Observer.Value != horse.InstanceId || evidence.ObservedTick < 0 ||
                evidence.ObservedTick <= entry.State.LastAlarmTick || evidence.ObservedTick > tick ||
                evidence.ExpiresTick <= tick || !ValidPoint(evidence.Location) ||
                !(evidence.Confidence01 >= 0 && evidence.Confidence01 <= 1) ||
                evidence.Channel is not (StimulusChannel.Sight or StimulusChannel.Hearing))
                return false;

            ref var state = ref entry.State;
            state.LastAlarmTick = evidence.ObservedTick;
            state.Alarm = evidence.Confidence01;
            state.AlarmExpires = evidence.ExpiresTick;
            state.AlarmOrigin = evidence.Location;
            if (state.Alarm >= entry.Definition.AlarmHigh && !state.Frightened)
            {
                state.Frightened = true;
                state.FleeRemaining = state.Rider.HasValue ? 0 : entry.Definition.FleeMetres;
                SetWaypoint(entry, null);
            }
            if (state.Alarm > entry.Definition.AlarmLow) state.CalmSince = -1;
            return true;
        }

        // Map edits invalidate the active order. A new waypoint starts only on StartWaypoint.
        public void InvalidateWaypoint(in SubjectRef horse)
        {
            if (horses.TryGetValue(horse, out var entry)) SetWaypoint(entry, null);
        }

        public bool Interrupt(in ActionExecutionId execution)
        {
            if (!riders.TryGetValue(execution.Driver.InstanceId ?? string.Empty, out var entry) ||
                !Nullable.Equals(entry.Transition, execution)) return false;
            CancelTransition(entry);
            return true;
        }

        // Wired to the committed incapacity receipt, before time advances toward respawn.
        public bool RemoveIncapacitated(in SubjectRef horse, in SubjectRef incapacitated, in ActionExecutionId cause,
            in AgentWorldPoint motorOrigin, long tick)
        {
            if (!horses.TryGetValue(horse, out var entry) || tick < entry.State.Tick || !ValidExecution(cause) ||
                !ValidPoint(motorOrigin) || !incapacitated.Equals(horse) &&
                !Nullable.Equals(entry.State.Rider, incapacitated) &&
                (entry.Transition is not { } transition || !transition.Driver.Equals(incapacitated))) return false;

            CancelTransition(entry);
            SetWaypoint(entry, null);
            entry.State.Gait = null;
            if (!entry.State.Rider.HasValue) return true;

            if (!entry.State.PendingRelease.HasValue)
            {
                entry.State.PendingRelease = cause;
                entry.State.PendingOrigin = motorOrigin;
            }
            entry.Phase = SeatPhase.Dismounting;
            TryPlaceIncapacitated(entry, tick);
            return true;
        }

        public void Step(in SubjectRef horse, long tick)
        {
            if (!horses.TryGetValue(horse, out var entry) || tick <= entry.State.Tick) return;
            if (tick - entry.State.Tick != 1)
                throw new ArgumentException("Mount travel requires contiguous fixed ticks.", nameof(tick));

            ref var state = ref entry.State;
            state.Tick = tick;
            UpdateAlarm(entry);
            state.Gait = null;

            if (state.PendingRelease.HasValue)
            {
                TryPlaceIncapacitated(entry, tick);
                return;
            }

            if (!world.TryReadHorse(horse, state.Rider, out var frame) || !frame.Living) return;
            if (entry.Transition.HasValue)
            {
                StepPair(entry, frame, tick);
                return;
            }

            if (!ValidFrame(frame)) throw new InvalidOperationException("Invalid mount body/load read.");
            if (state.Rider is { } rider && (!world.TryReadRider(rider, out _, out var alive) || !alive))
            {
                SetWaypoint(entry, null);
                return;
            }

            bool manual = state.Rider.HasValue && entry.InputTick == tick &&
                entry.Input.sqrMagnitude > entry.Definition.DeadZone * entry.Definition.DeadZone;
            if (manual) SetWaypoint(entry, null);
            float supportedKg = frame.BodyKg + frame.CargoKg;
            if (!float.IsFinite(supportedKg)) throw new InvalidOperationException("Invalid total mount load.");
            var standing = footing.Probe(horse, frame.Position, frame.Position, null, supportedKg, tick, out _, out _);
            if (standing == StepSupport.Blocked)
            {
                StopTravel(entry, MountTravelStop.SupportLost);
                world.OnSupportLost(horse, tick);
                return;
            }
            if (standing != StepSupport.Ready)
            {
                WaitForPath(entry, frame.Position, standing);
                return;
            }

            if (StepMovement(entry, frame, supportedKg, manual)) return;
            state.Stamina = Math.Min(1, state.Stamina +
                entry.Definition.RecoveryPerSecond / SimulationClock.TicksPerSecond);
        }

        private bool BeginPair(MountEntry entry, in MountOrderReceipt receipt, SeatPhase phase)
        {
            var horse = receipt.Horse;
            var rider = receipt.Execution.Driver;
            string seat = entry.Definition.SeatId;
            int side = -1;
            if (!world.TryPairTarget(horse, rider, seat, phase, side, receipt.Tick, out _, out _))
            {
                side = 1;
                if (!world.TryPairTarget(horse, rider, seat, phase, side, receipt.Tick, out _, out _)) return false;
            }
            if (receipt.Tick > long.MaxValue - entry.Definition.ReservationTicks ||
                !participation.TryAcquire(receipt.Execution, ActionKind.Mount, horse)) return false;

            entry.Side = side;
            entry.Transition = receipt.Execution;
            entry.ReservationUntil = receipt.Tick + entry.Definition.ReservationTicks;
            entry.Phase = phase;
            return true;
        }

        private void StepPair(MountEntry entry, in MountFrame frame, long tick)
        {
            var execution = entry.Transition.Value;
            var rider = execution.Driver;
            var horse = entry.State.Horse;
            var phase = entry.Phase;
            string seat = entry.Definition.SeatId;
            if (!participation.Owns(execution) || tick >= entry.ReservationUntil ||
                !frame.SeatUsable || frame.Speed > entry.Definition.MountHorseMaxSpeed ||
                entry.State.Frightened && phase != SeatPhase.Dismounting ||
                !world.TryReadRider(rider, out var from, out bool alive) || !alive ||
                !world.TryPairTarget(horse, rider, seat, phase, entry.Side, tick, out var anchor, out bool phaseEnd) ||
                !ValidPoint(anchor) || from.RegionId != anchor.RegionId)
            {
                CancelTransition(entry);
                return;
            }

            float speedStep = entry.Definition.EntrySpeed / SimulationClock.TicksPerSecond;
            var position = Vector3.MoveTowards(from.Position, anchor.Position, speedStep);
            var to = new AgentWorldPoint(from.RegionId, position);
            bool reached = phaseEnd && Vector3.Distance(position, anchor.Position) <= entry.Definition.PairTolerance;
            bool? authority = reached && phase != SeatPhase.Approaching ? phase == SeatPhase.Mounting : null;

            if (!world.TryMoveRider(horse, rider, seat, from, to, phase, authority, tick))
            {
                CancelTransition(entry);
                return;
            }
            if (!reached) return;
            if (phase == SeatPhase.Approaching)
            {
                entry.Phase = SeatPhase.Mounting;
                return;
            }
            CommitSeat(entry, execution, rider, phase == SeatPhase.Mounting, tick);
        }

        private void CommitSeat(MountEntry entry, in ActionExecutionId execution, in SubjectRef rider, bool occupied,
            long tick)
        {
            ref var state = ref entry.State;
            state.Rider = occupied ? rider : null;
            state.PendingRelease = null;
            state.PendingOrigin = null;
            state.SeatRevision = checked(state.SeatRevision + 1);
            CancelTransition(entry);
            if (!occupied) riders.Remove(rider.InstanceId);

            SeatCommitted?.Invoke(new SeatChanged(execution, state.Horse, entry.Definition.SeatId,
                new AgentId(rider.InstanceId), occupied, tick, state.SeatRevision));
        }

        private void CancelTransition(MountEntry entry)
        {
            if (entry.Transition is { } execution)
            {
                participation.Release(execution);
                if (!entry.State.Rider.HasValue) riders.Remove(execution.Driver.InstanceId);
            }
            entry.Transition = null;
            entry.Phase = entry.State.Rider.HasValue ? SeatPhase.Seated : SeatPhase.OnFoot;
        }

        private void TryPlaceIncapacitated(MountEntry entry, long tick)
        {
            var rider = entry.State.Rider.Value;
            if (world.TryReleaseIncapacitated(entry.State.Horse, rider, entry.Definition.SeatId,
                entry.State.PendingOrigin.Value, tick))
                CommitSeat(entry, entry.State.PendingRelease.Value, rider, false, tick);
        }

        private bool StepMovement(MountEntry entry, in MountFrame frame, float supportedKg, bool manual)
        {
            ref var state = ref entry.State;
            var profile = entry.Definition;
            var gaits = profile.Gaits;
            long tick = state.Tick;
            Vector3 direction;
            int requested = 0;
            float maxTravel = float.PositiveInfinity;
            if (manual)
            {
                direction = new Vector3(entry.Input.x, 0, entry.Input.y);
                requested = Math.Max(0, profile.IndexOf(entry.RequestedGait));
            }
            else if (state.Waypoint is { } waypoint)
            {
                if (waypoint.RegionId == frame.Position.RegionId &&
                    Vector3.Distance(waypoint.Position, frame.Position.Position) <= profile.ArrivalMetres)
                {
                    StopTravel(entry, MountTravelStop.Arrived);
                    return false;
                }
                var status = world.ResolveSegment(state.Horse, frame.Position, waypoint, profile.MaxSegmentMetres,
                    tick, out var segment);
                if (status != StepSupport.Ready)
                {
                    WaitForPath(entry, waypoint, status);
                    return false;
                }
                if (segment.RegionId != frame.Position.RegionId || !ValidPoint(segment))
                    throw new InvalidOperationException("Route segment must be resolved inside the current region.");
                direction = segment.Position - frame.Position.Position;
                maxTravel = direction.magnitude;
                direction = direction.normalized;
                requested = gaits.Length - 1;
            }
            else if (!state.Rider.HasValue && state.Frightened && state.FleeRemaining > 0 &&
                state.AlarmOrigin is { } origin && origin.RegionId == frame.Position.RegionId)
            {
                direction = (frame.Position.Position - origin.Position).normalized;
                maxTravel = state.FleeRemaining;
                requested = profile.IndexOf(profile.AlarmGait);
            }
            else if (!state.Rider.HasValue && !state.Frightened && world.TryReadRoutineTarget(state.Horse, tick, out var site) &&
                site.RegionId == frame.Position.RegionId && ValidPoint(site))
            {
                direction = site.Position - frame.Position.Position;
                maxTravel = direction.magnitude;
                direction = direction.normalized;
            }
            else return false;

            direction.y = 0;
            if (state.Frightened) requested = Math.Min(requested, profile.IndexOf(profile.AlarmGait));
            var blocked = StepSupport.Blocked;
            for (int i = requested; i >= 0; i--)
            {
                var gait = gaits[i];
                if (state.Stamina < gait.MinimumStamina || frame.CargoKg > gait.MaximumCargo) continue;
                float travel = Math.Min(maxTravel, gait.MetresPerSecond * frame.LoadMultiplier * frame.LegMultiplier *
                    frame.TerrainMultiplier / SimulationClock.TicksPerSecond);
                if (travel <= 0 || direction.sqrMagnitude == 0) continue;

                var target = new AgentWorldPoint(frame.Position.RegionId, frame.Position.Position + direction * travel);
                var status = footing.Probe(state.Horse, frame.Position, target, gait.Id, supportedKg, tick,
                    out var supportedTo, out long revision);
                if (status != StepSupport.Ready || supportedTo.Position.Equals(frame.Position.Position) ||
                    !world.TryCommitStep(state.Horse, frame.Position, supportedTo, gait.Id, revision, tick))
                {
                    if (status == StepSupport.Unknown) blocked = StepSupport.Unknown;
                    continue;
                }

                state.Gait = gait.Id;
                state.Stamina = Math.Max(0, state.Stamina - gait.DrainPerSecond / SimulationClock.TicksPerSecond);
                if (!state.Rider.HasValue && state.Frightened)
                    state.FleeRemaining = Math.Max(0, state.FleeRemaining -
                        Vector3.Distance(frame.Position.Position, supportedTo.Position));
                state.BlockedSince = -1;
                entry.RevalidateWaypoint = false;
                return true;
            }

            if (state.Waypoint is { } goal) WaitForPath(entry, goal, blocked);
            else if (!state.Rider.HasValue && state.Frightened) state.FleeRemaining = 0;
            return false;
        }

        private void WaitForPath(MountEntry entry, in AgentWorldPoint target, StepSupport status)
        {
            ref var state = ref entry.State;
            if (status == StepSupport.Unknown) world.RequestStream(target);
            if (!state.Waypoint.HasValue) return;
            if (state.BlockedSince < 0) state.BlockedSince = state.Tick;
            if (state.Tick - state.BlockedSince >= entry.Definition.BlockedTimeout)
                StopTravel(entry, status == StepSupport.Unknown ? MountTravelStop.StreamTimeout : MountTravelStop.RouteBlocked);
        }

        private void StopTravel(MountEntry entry, MountTravelStop cause)
        {
            if (!entry.State.Waypoint.HasValue) return;
            SetWaypoint(entry, null);
            TravelStopped?.Invoke(entry.State.Horse, cause, entry.State.Tick);
        }

        private bool IsRegisteredHorse(string id)
        {
            foreach (var horse in horses.Keys)
                if (horse.InstanceId == id) return true;
            return false;
        }

        private static void SetWaypoint(MountEntry entry, AgentWorldPoint? waypoint)
        {
            entry.State.Waypoint = waypoint;
            entry.State.BlockedSince = -1;
            entry.RevalidateWaypoint = false;
        }

        private static void UpdateAlarm(MountEntry entry)
        {
            ref var state = ref entry.State;
            if (state.Tick >= state.AlarmExpires) state.Alarm = 0;
            if (!state.Frightened || state.Alarm > entry.Definition.AlarmLow) return;
            if (state.CalmSince < 0) state.CalmSince = state.Tick;
            if (state.Tick - state.CalmSince < entry.Definition.CalmTicks) return;
            state.Frightened = false;
            state.FleeRemaining = 0;
        }

        private static bool ValidOrder(in MountOrderReceipt receipt) =>
            ValidAgent(receipt.Execution.Driver) && receipt.Execution.Number >= 0 && receipt.Tick >= 0 &&
            (receipt.Order switch
            {
                RideOrder.StartWaypoint => receipt.Waypoint is { } waypoint && ValidPoint(waypoint),
                RideOrder.StopWaypoint or RideOrder.Mount or RideOrder.Dismount => !receipt.Waypoint.HasValue,
                _ => false
            });

        private static bool ValidAgent(in SubjectRef subject) => subject.Kind == SubjectKind.Agent &&
            !string.IsNullOrWhiteSpace(subject.InstanceId) && subject.InstanceId == subject.InstanceId.Trim() &&
            subject.Generation >= 0;

        private static bool ValidExecution(in ActionExecutionId execution) => execution.Number >= 0 &&
            !string.IsNullOrWhiteSpace(execution.Driver.InstanceId) && execution.Driver.Generation >= 0;

        private static bool ValidPoint(in AgentWorldPoint point) => !string.IsNullOrWhiteSpace(point.RegionId) &&
            float.IsFinite(point.Position.x) && float.IsFinite(point.Position.y) && float.IsFinite(point.Position.z);

        private static bool ValidFrame(in MountFrame frame) => ValidPoint(frame.Position) &&
            float.IsFinite(frame.Speed) && frame.Speed >= 0 && float.IsFinite(frame.BodyKg) && frame.BodyKg > 0 &&
            float.IsFinite(frame.CargoKg) && frame.CargoKg >= 0 &&
            frame.LoadMultiplier > 0 && frame.LoadMultiplier <= 1 && frame.LegMultiplier >= 0 &&
            frame.LegMultiplier <= 1 && float.IsFinite(frame.TerrainMultiplier) && frame.TerrainMultiplier >= 0;
    }
}
