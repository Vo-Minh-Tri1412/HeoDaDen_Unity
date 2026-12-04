using System;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.MountTravel;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Localization;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost : IMountWorld, IAgentFooting
    {
        private const string HorseWalk = "walk", HorseRun = "run";
        private static readonly SubjectRef HorseSubject = new(SubjectKind.Agent, ExpeditionSupplies.HorseHolder, 0);
        private readonly MochiGrove.Gameplay.Runtime.Actions.ActionCoordinator horseActionGate = new();
        private MountTravelSystem mountTravel;
        private ActionExecutionId mountTransition;
        private Vector2 horseInput;
        private bool horseSprint;
        private float horseSpeed;
        private Vector3 horseWindVelocity;

        private void BindMountTravel()
        {
            if (supplies == null) return;
            var save = Session.Expedition.State;
            var tune = tuning.expedition;
            float speed = actor.BaseWalkSpeed * tune.mountSpeed;
            // TODO(author): gait ratios, mount load limits and side anchor stand-ins for the rig.
            var def = new MountDefinition("sandbox-horse", "saddle",
                new[] { new MountGait(HorseWalk, speed, 0, 0, 220),
                    new MountGait(HorseRun, speed * 1.65f, tune.staminaDrain / 100, .02f, 140) },
                tune.staminaRecovery / 100, .75f, .25f, 60, 7, .6f, 3.4f, .045f, 300, .1f,
                AutoRideArrivalRadius, AutoRideMaxSegment, 45, HorseWalk);
            mountTravel = new MountTravelSystem(this, this, sessionActions, _ => def,
                new[] { new MountState
                {
                    Horse = HorseSubject, DefinitionId = def.Id, CargoContainerId = ExpeditionSupplies.SaddlebagId,
                    Rider = save.mounted ? TravellerSubject : (SubjectRef?)null, SeatRevision = save.mounted ? 1 : 0,
                    Tick = AgentTick, Stamina = save.mountStamina / 100,
                    CalmSince = -1, BlockedSince = -1, LastAlarmTick = -1
                } });
            mountTravel.SeatCommitted += OnSeatCommitted;
            mountTravel.TravelStopped += (_, stop, _) => Say(GameStrings.Get(stop == MountTravelStop.Arrived
                ? "notice.autoride_arrived" : "notice.autoride_blocked"));
            if (save.mounted)
            {
                actor.Motor.Controller.enabled = false;
                actor.transform.position = SaddleRoot();
            }
        }

        private Vector3 SaddleRoot() => horse.position + Vector3.up * .12f;

        internal SeatPhase SandboxSeatPhase => mountTravel != null && mountTravel.TryRead(HorseSubject, out var seat)
            ? seat.phase : SeatPhase.OnFoot;

        private bool PairingMount => SandboxSeatPhase is SeatPhase.Approaching or SeatPhase.Mounting or SeatPhase.Dismounting;

        internal bool RequestMountOrder()
        {
            if (mountTravel == null || !Session.IsField || recovering || PairingMount || CarriesAgent ||
                !Mounted && (!NearHorse || !actor.Motor.Grounded || Session.Expedition.State.mountAlarmUntil > Session.Data.clock))
                return false;
            actor.Interaction.Cancel();
            var execution = new ActionExecutionId(TravellerSubject, ++sessionExecution);
            if (!mountTravel.TryOrder(execution, HorseSubject, AgentTick,
                Mounted ? RideOrder.Dismount : RideOrder.Mount, null)) return false;
            mountTransition = execution;
            cargoOpen = false;
            actor.Motor.ResetVelocity();
            actor.Motor.Controller.enabled = false;
            return true;
        }

        private void OnSeatCommitted(SeatChanged fact)
        {
            var state = Session.Expedition.State;
            state.mounted = fact.Occupied;
            ApplyRiding();
            Say(GameStrings.Get(fact.Occupied ? "notice.mounted" : "notice.dismounted"));
        }

        private void ReleaseMountForDeath(Vector3 position)
        {
            if (mountTravel == null) return;
            if (mountTransition.Number > 0) mountTravel.Interrupt(mountTransition);
            if (!Mounted)
            {
                actor.Motor.Controller.enabled = true;
                return;
            }
            var execution = new ActionExecutionId(TravellerSubject, ++sessionExecution);
            mountTravel.RemoveIncapacitated(HorseSubject, TravellerSubject, execution, AgentPoint(position), AgentTick);
        }

        private GameplayInputFrame MountMotorInput(in GameplayInputFrame input)
        {
            horseInput = Mounted && !PairingMount ? input.Move : Vector2.zero;
            horseSprint = input.Sprint && !Exhausted;
            if (PairingMount)
                return new GameplayInputFrame(Vector2.zero, input.Pointer, false, false, false, input.DrawReleased,
                    false, false, input.Pause);
            if (!Mounted) return input;
            if (input.Aim)
            {
                var facing = view.Forward;
                facing.y = 0;
                if (facing.sqrMagnitude > .001f) actor.transform.rotation = Quaternion.LookRotation(facing);
            }
            return new GameplayInputFrame(Vector2.zero, input.Pointer, input.Attack && input.Aim, input.Aim,
                input.DrawPressed, input.DrawReleased, false, false, input.Pause);
        }

        private void StepMountTravel()
        {
            if (mountTravel == null) return;
            long tick = AgentTick;
            var state = Session.Expedition.State;
            var away = horse.position - Session.Data.titan;
            away.y = 0;
            var tune = tuning.expedition;
            if (Session.IsField && Session.Data.titanHp > 0 && away.sqrMagnitude < tune.mountAlarmRange * tune.mountAlarmRange &&
                ((MissionField)field).IsUnoccluded(horse.position + Vector3.up, Session.Data.titan + Vector3.up * 3, blockers))
            {
                long expires = tick + System.Math.Max(1, (int)(tune.mountAlarmSeconds * 60));
                var evidence = new AgentEvidence("horse:titan", AgentEvidenceKind.ConfirmedSighting, "the-blue",
                    new AgentId(HorseSubject.InstanceId), new AgentId(titanSubject.InstanceId), AgentPoint(Session.Data.titan),
                    0, StimulusChannel.Sight, 1, tick, expires);
                mountTravel.ObserveAlarm(HorseSubject, HorseSubject, evidence, tick);
                if (state.mountAlarmUntil <= Session.Data.clock) Say(GameStrings.Get("notice.horse_spooked"));
                state.mountAlarmUntil = Session.Data.clock + tune.mountAlarmSeconds;
            }
            horseSpeed = 0;
            if (Mounted && !ShellPaused && !TradeOpen && !recovering && !sandbox.Orb.Active &&
                panel == MochiGrove.PlayerFoundation.Contracts.PlayerPanel.None)
            {
                var direction = Vector3.ProjectOnPlane(view.Forward, Vector3.up).normalized * horseInput.y +
                    Vector3.ProjectOnPlane(view.Right, Vector3.up).normalized * horseInput.x;
                mountTravel.Steer(TravellerSubject, new Vector2(direction.x, direction.z), horseSprint ? HorseRun : HorseWalk, tick);
            }
            mountTravel.Step(HorseSubject, tick);
            if (sandbox.Wind is { } wind && !PairingMount)
            {
                var body = wind.Tuning.HorseBody;
                body.x += supplies.Ledger.CarriedMass(ExpeditionSupplies.HorseHolder);
                if (Mounted) body.x += wind.Tuning.PlayerBody.x + inventory.Bag.CarriedMass;
                if (wind.Slide(horse, body, 1, AutoRideHorseRadius,
                        (float)MochiGrove.Gameplay.Runtime.Timing.SimulationClock.StepSeconds,
                        ref horseWindVelocity, out var downwind))
                {
                    state.mount = horse.position = downwind;
                    if (Mounted) actor.transform.position = SaddleRoot();
                }
            }
            CommitHorseFootfall();
            if (mountTravel.TryRead(HorseSubject, out var seat)) state.mountStamina = seat.stamina01 * 100;
            if (!PairingMount && !Mounted && !actor.Motor.Controller.enabled) actor.Motor.Controller.enabled = true;
            if (!NearHorse || Mounted) cargoOpen = false;
        }

        bool IMountWorld.TryReadHorse(in SubjectRef subject, SubjectRef? rider, out MountFrame frame)
        {
            frame = default;
            if (!subject.Equals(HorseSubject) || !horse || supplies == null) return false;
            float cargo = supplies.Ledger.CarriedMass(ExpeditionSupplies.HorseHolder);
            if (rider.HasValue) cargo += 65 + inventory.Bag.CarriedMass;
            frame = new MountFrame(AgentPoint(horse.position), horseSpeed, 420, cargo, HorsePace, 1,
                1, Session.IsField, true);
            return true;
        }

        bool IMountWorld.TryReadRider(in SubjectRef rider, out AgentWorldPoint pose, out bool alive)
        {
            pose = AgentPoint(actor.transform.position);
            alive = vitals.Health > 0 && !recovering;
            return rider.Equals(TravellerSubject);
        }

        bool IMountWorld.TryPairTarget(in SubjectRef subject, in SubjectRef rider, string seatId, SeatPhase phase,
            int side, long tick, out AgentWorldPoint destination, out bool phaseEnd)
        {
            phaseEnd = true;
            destination = default;
            var terrain = (MissionField)field;
            if (phase == SeatPhase.Approaching && side < 0 &&
                Vector3.Dot(actor.transform.position - horse.position, horse.right) > .1f &&
                terrain.SupportAt(horse.position + horse.right * 1.2f, false) == FieldReadiness.Ready) return false;
            Vector3 near = horse.position + horse.right * (side * 1.2f);
            if (terrain.SupportAt(near, false) != FieldReadiness.Ready || !terrain.TrySurface(near, out var hit) ||
                Vector3.Angle(hit.normal, Vector3.up) > 30) return false;
            destination = AgentPoint(phase == SeatPhase.Mounting ? SaddleRoot() : hit.point + Vector3.up * .12f);
            return true;
        }

        bool IMountWorld.TryMoveRider(in SubjectRef subject, in SubjectRef rider, string seatId, in AgentWorldPoint from,
            in AgentWorldPoint to, SeatPhase phase, bool? seatAuthority, long tick)
        {
            var terrain = (MissionField)field;
            if (Physics.Linecast(from.Position + Vector3.up * .8f, to.Position + Vector3.up * .8f, out var hit,
                blockers, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(horse))
                return false;
            if (phase == SeatPhase.Approaching && terrain.SupportAt(to.Position, false) != FieldReadiness.Ready) return false;
            var controller = actor.Motor.Controller;
            bool wasEnabled = controller.enabled;
            controller.enabled = false;
            actor.transform.position = to.Position;
            controller.enabled = seatAuthority.HasValue ? !seatAuthority.Value : wasEnabled;
            return true;
        }

        bool IMountWorld.TryReleaseIncapacitated(in SubjectRef subject, in SubjectRef rider, string seatId,
            in AgentWorldPoint origin, long tick)
        {
            actor.Motor.Controller.enabled = true;
            return true;
        }

        StepSupport IMountWorld.ResolveSegment(in SubjectRef subject, in AgentWorldPoint from, in AgentWorldPoint goal,
            float maxMetres, long tick, out AgentWorldPoint directionTarget)
        {
            directionTarget = default;
            var terrain = (MissionField)field;
            Vector3 target = from.Position + Vector3.ClampMagnitude(goal.Position - from.Position, maxMetres);
            if (terrain.StreamAt(target, true) != FieldReadiness.Ready) return StepSupport.Unknown;
            horseNavigator ??= terrain.CreateNavigation(blockers, false, AutoRideHorseRadius);
            if (!horseNavigator.Advance(from.Position, target, Session.Data.clock, 1, out var grounded)) return StepSupport.Blocked;
            directionTarget = AgentPoint(grounded);
            return StepSupport.Ready;
        }

        StepSupport IAgentFooting.Probe(in SubjectRef subject, in AgentWorldPoint from, in AgentWorldPoint to,
            string gaitId, float supportedKg, long tick, out AgentWorldPoint supportedTo, out long worldRevision)
        {
            supportedTo = default;
            worldRevision = field.RouteRevision;
            var terrain = (MissionField)field;
            var support = terrain.SupportAt(to.Position, false);
            if (support != FieldReadiness.Ready)
                return support == FieldReadiness.Unknown ? StepSupport.Unknown : StepSupport.Blocked;
            if ((from.Position - to.Position).sqrMagnitude < .000001f) { supportedTo = to; return StepSupport.Ready; }
            if (!terrain.TryNavigationStep(from.Position, to.Position, false, AutoRideHorseRadius, blockers, out var ground))
                return StepSupport.Blocked;
            supportedTo = AgentPoint(ground);
            return StepSupport.Ready;
        }

        bool IMountWorld.TryCommitStep(in SubjectRef subject, in AgentWorldPoint from, in AgentWorldPoint to,
            string gait, long footingRevision, long tick)
        {
            if (footingRevision != field.RouteRevision) return false;
            var delta = Vector3.ProjectOnPlane(to.Position - from.Position, Vector3.up);
            horseSpeed = delta.magnitude * 60;
            if (delta.sqrMagnitude > .000001f) horse.rotation = Quaternion.LookRotation(delta);
            Session.Expedition.State.mount = horse.position = to.Position;
            if (Mounted)
            {
                actor.transform.position = SaddleRoot();
                if (!actor.Interaction.IsCapturing && horseInput.sqrMagnitude > .01f)
                    actor.transform.rotation = horse.rotation;
            }
            return true;
        }

        void IMountWorld.OnSupportLost(in SubjectRef subject, long tick) { }
        void IMountWorld.RequestStream(in AgentWorldPoint location) { }
        bool IMountWorld.TryReadRoutineTarget(in SubjectRef subject, long tick, out AgentWorldPoint target)
        { target = default; return false; }
    }
}
