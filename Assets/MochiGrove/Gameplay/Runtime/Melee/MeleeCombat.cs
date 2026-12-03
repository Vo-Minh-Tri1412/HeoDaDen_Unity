using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;
using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    /// <summary>Single-threaded C07 state owner. The host opens a tick before input and steps after ordinary motor movement.</summary>
    public sealed class MeleeCombat : IMeleeCombat
    {
        private readonly MeleeDefinitions definitions;
        private readonly IActionParticipation participation;
        private readonly IMeleeWorld world;
        private readonly IMeleeBindings bindings;
        private Dictionary<SubjectRef, MeleeActorState> actors = new();
        private readonly List<MeleeActorState> ordered = new();
        private Dictionary<ImpactKey, HitResolved?> landingReceipts = new();
        private Dictionary<ActionEffectKey, float> physicalCosts = new();
        private readonly List<LandingRead> landings = new();
        private readonly List<MeleeCandidate> candidates = new();
        private readonly List<MeleeCandidate> visitedAtTime = new();
        private readonly List<ContactRead> contacts = new();
        private readonly HashSet<ImpactKey> attemptedGuards = new();
        private readonly List<(Guid entryId, string coverageId, int layer)> coverage = new();
        private readonly Dictionary<Guid, (string id, int layer)> coveredEntries = new();
        private readonly List<HitResolved> stagedHits = new();
        private readonly List<(ActionExecutionId execution, string definitionId, int sequence,
            MeleePhase phase, long startTick, long? endTick)> stagedPhases = new();
        private long completedTick = -1;
        private long openTick = -1;
        private bool stepping;

        public bool IsFaulted { get; private set; }
        public long IndeterminateSweeps { get; private set; }

        public MeleeCombat(MeleeDefinitions definitions, IActionParticipation participation, IMeleeWorld world,
            IMeleeBindings bindings)
        {
            this.definitions = definitions ?? throw new ArgumentNullException(nameof(definitions));
            this.participation = participation ?? throw new ArgumentNullException(nameof(participation));
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            this.bindings = bindings ?? throw new ArgumentNullException(nameof(bindings));
        }

        public bool Register(in SubjectRef actor, string profileId, float staminaFraction = 1, float balanceFraction = 1)
        {
            if (IsFaulted || stepping || !MeleeRules.Agent(actor) || !MeleeRules.Unit(staminaFraction) ||
                !MeleeRules.Unit(balanceFraction) || !definitions.TryResources(profileId, out var profile) ||
                !TryRead(actor, out var read)) return false;
            var state = new MeleeActorState(actor, profile, staminaFraction, balanceFraction);
            state.SetBalanceCap(read.Pose.StanceFactor, read.FunctionalSupport);
            state.Balance = state.BalanceCap * balanceFraction;
            if (!actors.TryAdd(actor, state)) return false;
            ordered.Add(state);
            ordered.Sort(CompareActors);
            return true;
        }

        // A streamed-out live actor retains resources and durable deadlines in the owner section.
        public void Suspend(in SubjectRef actor)
        {
            if (IsFaulted || stepping || !actors.TryGetValue(actor, out var state)) return;
            EndRun(state, Math.Max(0, Math.Max(openTick, completedTick)), true);
            LowerGuard(state);
            state.Buffered = null;
        }

        public bool Revive(in SubjectRef actor)
        {
            if (IsFaulted || stepping || !actors.TryGetValue(actor, out var state) ||
                state.Reaction != ReactionKind.Death || !TryRead(actor, out var read) || read.Hp <= 0) return false;
            state.Reaction = ReactionKind.None;
            state.ReactionUntil = 0;
            return true;
        }

        // Retire only after the registry and other owners have settled the old incarnation.
        public bool RetireActor(in SubjectRef actor)
        {
            if (IsFaulted || stepping || openTick >= 0 || stagedPhases.Count != 0 ||
                !actors.TryGetValue(actor, out var state) || state.Run != null || state.Guard.HasValue ||
                state.Buffered.HasValue) return false;
            ordered.Remove(state);
            return actors.Remove(actor);
        }

        public bool TryReadResources(in SubjectRef agent, out (float stamina, float staminaCap,
            float balance, float balanceCap, long reactionUntil) resources)
        {
            resources = default;
            if (IsFaulted || !actors.TryGetValue(agent, out var state)) return false;
            resources = ((float)state.Stamina, state.Profile.Stamina, (float)state.Balance, state.BalanceCap,
                state.ReactionUntil);
            return true;
        }

        public bool TrySetFacing(in ActionExecutionId execution, float yaw)
        {
            if (IsFaulted || stepping || !float.IsFinite(yaw) || !actors.TryGetValue(execution.Driver, out var actor) ||
                actor.Run == null || !actor.Run.Intent.Execution.Equals(execution)) return false;
            actor.Run.TargetYaw = yaw;
            return true;
        }

        public void BeginTick(long tick)
        {
            if (IsFaulted || stepping || tick < 0 || tick > long.MaxValue - int.MaxValue || tick <= completedTick ||
                (completedTick >= 0 && tick != completedTick + 1) || (openTick >= 0 && openTick != tick))
                throw new InvalidOperationException("Invalid Melee tick boundary.");
            if (openTick == tick) return;
            openTick = tick;

            try
            {
                foreach (var state in ordered)
                {
                    if (!TryRead(state.Actor, out var read)) continue;
                    state.SetBalanceCap(read.Pose.StanceFactor, read.FunctionalSupport);
                    state.ExpireReaction(tick, read.Grounded && read.Support > 0);
                    if (read.Hp == 0)
                    {
                        ApplyReaction(state, ReactionKind.Death, tick);
                        continue;
                    }
                    if (state.Run != null)
                    {
                        if (state.Run.PhaseAt(tick) == MeleePhase.Finished) EndRun(state, tick, false);
                        else if (!StillValid(state.Run, read)) EndRun(state, tick, true);
                    }
                    if (state.Buffered is { } buffered)
                    {
                        if (tick > buffered.expires) state.Buffered = null;
                        else if (state.Run == null || state.Run.Move.CanCancel(state.Run.Elapsed(tick)))
                        {
                            state.Buffered = null;
                            TryAdmit(state, buffered.intent, tick, read, allowBuffer: false);
                        }
                    }
                }
            }
            catch
            {
                IsFaulted = true;
                throw;
            }
        }

        public MeleeAdmission Submit(in MeleeIntent intent)
        {
            if (IsFaulted || stepping) return MeleeAdmission.Unavailable;
            if (!MeleeRules.Agent(intent.Driver) || intent.Execution.Number <= 0 || intent.RequestSequence <= 0 ||
                !float.IsFinite(intent.Control.facingYaw) || !MeleeRules.Unit(Math.Abs(intent.Control.stepX)) ||
                !MeleeRules.Unit(Math.Abs(intent.Control.stepZ)) || !actors.TryGetValue(intent.Driver, out var actor))
                return MeleeAdmission.Rejected;
            if (intent.RequestSequence == actor.RequestSequence)
                return SameIntent(actor.LastIntent, intent) ? MeleeAdmission.Duplicate : MeleeAdmission.Rejected;
            if (intent.RequestSequence < actor.RequestSequence || intent.Execution.Number <= actor.ExecutionNumber ||
                intent.Tick < 0 || intent.Tick > long.MaxValue - int.MaxValue || intent.Tick <= completedTick ||
                (completedTick >= 0 && intent.Tick != completedTick + 1) ||
                (openTick >= 0 && openTick != intent.Tick)) return MeleeAdmission.Rejected;

            BeginTick(intent.Tick);
            if (!TryRead(actor.Actor, out var read)) return MeleeAdmission.Unavailable;
            MeleeAdmission status;
            try { status = TryAdmit(actor, intent, intent.Tick, read); }
            catch
            {
                IsFaulted = true;
                throw;
            }
            if (status is MeleeAdmission.Accepted or MeleeAdmission.Buffered)
            {
                actor.RequestSequence = intent.RequestSequence;
                actor.ExecutionNumber = intent.Execution.Number;
                actor.LastIntent = intent;
            }
            return status;
        }

        public bool QueueLanding(in LandingRead landing)
        {
            if (IsFaulted || stepping || !MeleeRules.Agent(landing.Key.Execution.Driver) || landing.Key.Execution.Number <= 0 ||
                string.IsNullOrWhiteSpace(landing.Key.WindowId) || !string.IsNullOrEmpty(landing.Key.WorldFeatureId) ||
                !landing.Key.Recipient.HasValue || !MeleeRules.Agent(landing.Key.Recipient.Value) ||
                !Nullable.Equals(landing.Key.Recipient, landing.Contact.Recipient) ||
                (landing.Contact.Kind != ContactKind.Part && landing.Contact.Kind != ContactKind.WholeBody) ||
                !ValidContact(landing.Contact) || landing.Tick <= completedTick ||
                (openTick >= 0 && landing.Tick < openTick) || !MeleeRules.Nonnegative(landing.NormalSpeedMps) ||
                !definitions.TryLanding(landing.LandingProfileId, out _) || landingReceipts.ContainsKey(landing.Key)) return false;

            foreach (var pending in landings)
                if (pending.Key.Equals(landing.Key)) return false;
            landings.Add(landing);
            return true;
        }

        public bool HasLandingReceipt(in ImpactKey key) => !IsFaulted && landingReceipts.ContainsKey(key);

        /// <summary>Prepare W4 entry/release effort while the shared pair lease is still held.</summary>
        public HitCommitStatus PreparePhysicalCost(in ActionEffectKey key, float baseCost, long tick,
            out MeleePhysicalCostQuote quote)
        {
            quote = default;
            if (IsFaulted || stepping || !ValidPhysicalKey(key) || !MeleeRules.Nonnegative(baseCost))
                return HitCommitStatus.Rejected;
            if (physicalCosts.TryGetValue(key, out float prior))
                return baseCost == prior ? HitCommitStatus.AlreadyCommitted : HitCommitStatus.Rejected;
            if (tick < 0 || tick != openTick || !participation.Owns(key.Execution)) return HitCommitStatus.Stale;
            if (!actors.TryGetValue(key.Execution.Driver, out var actor) || !TryRead(actor.Actor, out var read))
                return HitCommitStatus.Unavailable;
            float effort = Math.Clamp(actor.Profile.Effort.Sample(read.Load), actor.Profile.MinEffort, actor.Profile.MaxEffort);
            float cost = baseCost * effort;
            if (!read.Pose.LoadLegal || !read.Grounded || read.Support <= 0 || read.Hp <= 0 || read.Pose.Held ||
                actor.Reaction != ReactionKind.None || !MeleeRules.Nonnegative(cost) || actor.Stamina < cost)
                return HitCommitStatus.Rejected;
            quote = new MeleePhysicalCostQuote(this, key, tick, read.Revision, baseCost, cost);
            return HitCommitStatus.Committed;
        }

        /// <summary>Finalize the prepared cost once inside the W4 owner transaction.</summary>
        public HitCommitStatus CommitPhysicalCost(in MeleePhysicalCostQuote quote)
        {
            if (quote.Owner != this) return HitCommitStatus.Rejected;
            var status = PreparePhysicalCost(quote.Key, quote.BaseCost, quote.Tick, out var fresh);
            if (status != HitCommitStatus.Committed) return status;
            if (fresh.Revision != quote.Revision || fresh.Cost != quote.Cost) return HitCommitStatus.Stale;
            physicalCosts.Add(quote.Key, quote.BaseCost);
            actors[quote.Key.Execution.Driver].Spend(quote.Cost, quote.Tick);
            return HitCommitStatus.Committed;
        }

        public bool RetirePhysicalCost(in ActionEffectKey key) =>
            !IsFaulted && !stepping && openTick < 0 && physicalCosts.Remove(key);

        public bool TryReadLandingReceipt(in ImpactKey key, out HitResolved receipt)
        {
            receipt = default;
            if (IsFaulted || !landingReceipts.TryGetValue(key, out var fact) || !fact.HasValue) return false;
            receipt = fact.Value;
            return true;
        }

        public void Step(long tick, List<HitResolved> impacts,
            List<(ActionExecutionId execution, string definitionId, int sequence,
                MeleePhase phase, long startTick, long? endTick)> phases)
        {
            if (impacts == null) throw new ArgumentNullException(nameof(impacts));
            if (phases == null) throw new ArgumentNullException(nameof(phases));
            if (!IsFaulted && !stepping && tick == completedTick) return;
            BeginTick(tick);
            stepping = true;
            try
            {
                foreach (var actor in ordered) Advance(actor, tick);
                Collect(tick, 0);
                long revision = bindings.GeometryRevision;
                ushort time = 0;
                bool restartedAtTime = false;
                for (int i = 0; i < candidates.Count; i++)
                {
                    MeleeCandidate candidate = candidates[i];
                    if (candidate.Contact.TimeOfImpact != time)
                    {
                        time = candidate.Contact.TimeOfImpact;
                        visitedAtTime.Clear();
                        restartedAtTime = false;
                    }
                    if (restartedAtTime && WasVisited(candidate)) continue;
                    visitedAtTime.Add(candidate);
                    Resolve(candidate, tick, i);
                    if (revision == bindings.GeometryRevision) continue;

                    // New geometry can be hit at the current time, even when its stable tie-break precedes its cause.
                    revision = bindings.GeometryRevision;
                    Collect(tick, time);
                    restartedAtTime = true;
                    i = -1;
                }
                for (int i = landings.Count - 1; i >= 0; i--)
                    if (landings[i].Tick <= tick) landings.RemoveAt(i);
                foreach (var actor in ordered) Regen(actor, tick);
                impacts.AddRange(stagedHits);
                phases.AddRange(stagedPhases);
                completedTick = tick;
                openTick = -1;
            }
            catch
            {
                IsFaulted = true;
                throw;
            }
            finally
            {
                stepping = false;
                attemptedGuards.Clear();
                visitedAtTime.Clear();
                stagedHits.Clear();
                stagedPhases.Clear();
                candidates.Clear();
            }
        }

        /// <summary>Advance an event-free interval. The scheduler is responsible for keeping these reads constant.</summary>
        public bool TryAdvanceIdle(long throughTick)
        {
            if (IsFaulted || stepping || openTick >= 0 || throughTick < completedTick ||
                (completedTick < 0 && throughTick < 0) || throughTick > long.MaxValue - int.MaxValue ||
                landings.Count != 0 || stagedPhases.Count != 0) return false;
            foreach (var actor in ordered)
            {
                if (actor.Run != null || actor.Guard.HasValue || actor.Buffered.HasValue ||
                    (actor.Reaction != ReactionKind.None && actor.ReactionUntil <= throughTick)) return false;
                if (TryRead(actor.Actor, out var read) && (read.Pose.Holding || (read.Hp == 0 && actor.Reaction != ReactionKind.Death)))
                    return false;
            }
            foreach (var actor in ordered)
            {
                if (!TryRead(actor.Actor, out var read)) continue;
                actor.SetBalanceCap(read.Pose.StanceFactor, read.FunctionalSupport);
                if (CanRegen(actor, read)) actor.Regen(completedTick + 1, throughTick);
            }
            completedTick = throughTick;
            return true;
        }

        public bool TryCapture(out MeleeSaveSection section)
        {
            section = null;
            if (IsFaulted || stepping || openTick >= 0 || landings.Count != 0 || stagedPhases.Count != 0) return false;
            var actorRows = new MeleeActorSave[ordered.Count];
            for (int i = 0; i < ordered.Count; i++)
            {
                var a = ordered[i];
                actorRows[i] = new MeleeActorSave
                {
                    ActorId = a.Actor.InstanceId, Generation = a.Actor.Generation, ResourceProfileId = a.Profile.Id,
                    Stamina = a.Stamina, Balance = a.Balance, StaminaReady = a.StaminaReady, BalanceReady = a.BalanceReady,
                    ReactionUntil = a.ReactionUntil, Reaction = a.Reaction, RequestSequence = a.RequestSequence,
                    ExecutionNumber = a.ExecutionNumber
                };
            }
            var rows = new MeleeReceiptSave[landingReceipts.Count];
            int index = 0;
            foreach (var entry in landingReceipts) rows[index++] = MeleeReceiptSave.Capture(entry.Key, entry.Value);
            Array.Sort(rows, CompareReceipts);
            var costRows = new MeleePhysicalCostSave[physicalCosts.Count];
            index = 0;
            foreach (var entry in physicalCosts) costRows[index++] = MeleePhysicalCostSave.Capture(entry.Key, entry.Value);
            Array.Sort(costRows, ComparePhysicalCosts);
            section = new MeleeSaveSection { Tick = completedTick, Actors = actorRows, Landings = rows, PhysicalCosts = costRows };
            return true;
        }

        /// <summary>Hydrate a fresh owner before binding controllers. Shared gate and Motor restore their own sections.</summary>
        public bool TryRestore(MeleeSaveSection section)
        {
            if (IsFaulted || completedTick != -1 || openTick != -1 || actors.Count != 0 || landings.Count != 0 ||
                section == null || section.Version != MeleeSaveSection.CurrentVersion || section.Tick < -1 ||
                section.Tick > long.MaxValue - int.MaxValue || section.Actors == null || section.Landings == null ||
                section.PhysicalCosts == null) return false;
            var restored = new Dictionary<SubjectRef, MeleeActorState>();
            foreach (var row in section.Actors)
            {
                if (row == null || !definitions.TryResources(row.ResourceProfileId, out var profile) ||
                    !(row.Stamina >= 0 && row.Stamina <= profile.Stamina) || !(row.Balance >= 0 && row.Balance <= profile.Balance) ||
                    row.StaminaReady < 0 || row.BalanceReady < 0 || row.RequestSequence < 0 || row.ExecutionNumber < 0 ||
                    !Enum.IsDefined(typeof(ReactionKind), row.Reaction) ||
                    (row.Reaction == ReactionKind.None ? row.ReactionUntil != 0 :
                        row.Reaction == ReactionKind.Death ? row.ReactionUntil != long.MaxValue : row.ReactionUntil <= section.Tick))
                    return false;
                var actor = new SubjectRef(SubjectKind.Agent, row.ActorId, row.Generation);
                if (!MeleeRules.Agent(actor) || !restored.TryAdd(actor, new MeleeActorState(actor, profile, 1, 1)
                    {
                        Stamina = row.Stamina, Balance = row.Balance, StaminaReady = row.StaminaReady,
                        BalanceReady = row.BalanceReady, Reaction = row.Reaction, ReactionUntil = row.ReactionUntil,
                        RequestSequence = row.RequestSequence, ExecutionNumber = row.ExecutionNumber
                    })) return false;
            }
            var receipts = new Dictionary<ImpactKey, HitResolved?>();
            foreach (var row in section.Landings)
                if (row == null || !row.TryRestore(section.Tick, out var fact) || !receipts.TryAdd(row.Key, fact)) return false;
            var costs = new Dictionary<ActionEffectKey, float>();
            foreach (var row in section.PhysicalCosts)
                if (row == null || !ValidPhysicalKey(row.Key) || !MeleeRules.Nonnegative(row.BaseCost) ||
                    !costs.TryAdd(row.Key, row.BaseCost)) return false;
            actors = restored;
            landingReceipts = receipts;
            physicalCosts = costs;
            ordered.AddRange(actors.Values);
            ordered.Sort(CompareActors);
            completedTick = section.Tick;
            return true;
        }

        // Call after Motor and the effect owner have durably retired this release key.
        public bool RetireLanding(in ImpactKey key) =>
            !IsFaulted && !stepping && openTick < 0 && landingReceipts.Remove(key);

        private MeleeAdmission TryAdmit(MeleeActorState actor, in MeleeIntent intent, long tick, in MeleeActorRead read,
            bool allowBuffer = true)
        {
            if (intent.Kind == MeleeIntentKind.LowerGuard)
            {
                if (!actor.Guard.HasValue) return MeleeAdmission.Rejected;
                LowerGuard(actor);
                return MeleeAdmission.Accepted;
            }
            if (!read.CanAct || read.Hp == 0 || !read.Grounded || read.Support <= 0 || read.Pose.Held || read.Pose.Holding ||
                !read.Pose.LoadLegal || actor.Reaction != ReactionKind.None || actor.Guard.HasValue)
                return MeleeAdmission.Rejected;

            if (intent.Kind == MeleeIntentKind.RaiseGuard)
            {
                if (actor.Run != null || actor.Stamina <= 0 || !definitions.TryGuard(intent.DefinitionId, out var guard) ||
                    !bindings.TryBindGuard(actor.Actor, read.Revision, guard) ||
                    !TryGrip(actor.Actor, read.Revision, guard.GripSocketId, out Guid shield) ||
                    !participation.TryAcquire(intent.Execution, ActionKind.Melee, null)) return MeleeAdmission.Rejected;
                actor.Guard = (guard, intent.Execution, tick, shield);
                return MeleeAdmission.Accepted;
            }

            if (!definitions.TryMove(intent.DefinitionId, out var move) || move.Kind != intent.Kind ||
                (move.RequiredPoseId != null && !StringComparer.Ordinal.Equals(move.RequiredPoseId, read.PoseId)))
                return MeleeAdmission.Rejected;
            if (!bindings.TryBindMove(actor.Actor, read.Revision, move, out var track, out float bonus) ||
                track == null || track.Ticks < move.Timing.MotionEnd || !float.IsFinite(bonus)) return MeleeAdmission.Unavailable;
            if (!TryGrip(actor.Actor, read.Revision, move.GripSocketId, out Guid grip)) return MeleeAdmission.Rejected;

            var current = actor.Run;
            float effort = Math.Clamp(actor.Profile.Effort.Sample(read.Load), actor.Profile.MinEffort, actor.Profile.MaxEffort);
            float cost = move.Stamina * effort;
            if (!MeleeRules.Nonnegative(cost) || (current != null && !current.Move.AllowsFollowUp(move.Id)))
                return MeleeAdmission.Rejected;
            if (current != null && !current.Move.CanCancel(current.Elapsed(tick)))
            {
                if (!allowBuffer || current.Move.BufferTicks == 0 || actor.Buffered.HasValue) return MeleeAdmission.Rejected;
                actor.Buffered = (intent, tick + current.Move.BufferTicks);
                return MeleeAdmission.Buffered;
            }
            if (actor.Stamina < cost) return MeleeAdmission.Rejected;

            if (current != null) EndRun(actor, tick, true);
            if (!participation.TryAcquire(intent.Execution,
                intent.Kind == MeleeIntentKind.Step ? ActionKind.Dodge : ActionKind.Melee, null)) return MeleeAdmission.Rejected;

            actor.Buffered = null;
            actor.Spend(cost, tick);
            var admitted = new MeleeIntent(intent.Execution, intent.RequestSequence, tick, intent.Kind, intent.DefinitionId,
                intent.Control, intent.TargetHint);
            var run = actor.RunSlot;
            run.Begin(admitted, move, track, grip, bonus, read.Pose.Yaw);
            actor.Run = run;
            Phase(run, run.PhaseAt(tick), tick);
            return MeleeAdmission.Accepted;
        }

        private void Advance(MeleeActorState actor, long tick)
        {
            if (!TryRead(actor.Actor, out var read))
            {
                EndRun(actor, tick, true);
                LowerGuard(actor);
                actor.Buffered = null;
                return;
            }
            actor.SetBalanceCap(read.Pose.StanceFactor, read.FunctionalSupport);
            if (actor.Guard is { } guard)
            {
                if (!read.CanAct || !read.Grounded || read.Support <= 0 || read.Pose.Held || read.Pose.Holding ||
                    !participation.Owns(guard.lease) ||
                    !bindings.TryBindGuard(actor.Actor, read.Revision, guard.profile) ||
                    !TryGrip(actor.Actor, read.Revision, guard.profile.GripSocketId, out Guid grip) || grip != guard.grip)
                    LowerGuard(actor);
                else
                {
                    actor.Spend(guard.profile.Upkeep / SimulationClock.TicksPerSecond, tick);
                    if (actor.Stamina <= 0) LowerGuard(actor);
                }
            }
            if (read.Pose.Holding)
            {
                actor.Spend(actor.Profile.HoldPerSecond / SimulationClock.TicksPerSecond, tick);
                if (actor.Stamina <= 0) bindings.EndHoldForExhaustion(actor.Actor, tick);
            }
            if (actor.Run is not { } run) return;
            if (!StillValid(run, read))
            {
                EndRun(actor, tick, true);
                return;
            }
            MeleePhase phase = run.PhaseAt(tick);
            if (phase != run.Phase) Phase(run, phase, tick);
            int elapsed = (int)run.Elapsed(tick);
            int sample = Math.Min(run.Move.Timing.MotionEnd, elapsed);
            int next = Math.Min(run.Move.Timing.MotionEnd, elapsed + 1);
            var a = run.Track.Sample(sample);
            var b = run.Track.Sample(next);
            float turn = run.Move.Turn(phase);
            run.Yaw = Mathf.MoveTowardsAngle(run.Yaw, run.TargetYaw, turn);
            if (!bindings.TryMove(actor.Actor, run.Intent.Execution, b.root - a.root,
                run.Yaw + b.yaw, run.Intent.Control.stepX, run.Intent.Control.stepZ)) EndRun(actor, tick, true);
        }

        private void Collect(long tick, ushort from)
        {
            candidates.Clear();
            foreach (var actor in ordered)
            {
                var run = actor.Run;
                if (run == null || !participation.Owns(run.Intent.Execution)) continue;
                var active = run.Move.Window(run.Elapsed(tick));
                if (!active.HasValue || StringComparer.Ordinal.Equals(run.StoppedWindow, active.Value.Id)) continue;

                contacts.Clear();
                if (world.CollectContacts(actor.Actor, tick,
                    (run.Track.Id, run.Intent.Tick, from, ushort.MaxValue, run.Yaw), contacts) != ContactQuery.Complete)
                {
                    contacts.Clear();
                    ushort midpoint = (ushort)((from + ushort.MaxValue + 1) / 2);
                    if (world.CollectContacts(actor.Actor, tick,
                            (run.Track.Id, run.Intent.Tick, from, midpoint, run.Yaw), contacts) != ContactQuery.Complete ||
                        (midpoint < ushort.MaxValue && world.CollectContacts(actor.Actor, tick,
                            (run.Track.Id, run.Intent.Tick, midpoint, ushort.MaxValue, run.Yaw), contacts) != ContactQuery.Complete))
                    {
                        IndeterminateSweeps++;
                        continue;
                    }
                }
                bool valid = true;
                foreach (var contact in contacts)
                    valid &= contact.TimeOfImpact >= from && ValidContact(contact);
                if (!valid)
                {
                    IndeterminateSweeps++;
                    continue;
                }
                foreach (var contact in contacts)
                {
                    if (contact.Recipient.HasValue && contact.Recipient.Value.Equals(actor.Actor)) continue;
                    candidates.Add(new MeleeCandidate(run, active.Value, contact));
                }
            }
            foreach (var landing in landings)
                if (landing.Tick == tick && landing.Contact.TimeOfImpact >= from &&
                    !landingReceipts.ContainsKey(landing.Key)) candidates.Add(new MeleeCandidate(landing));
            candidates.Sort();
        }

        private bool WasVisited(in MeleeCandidate candidate)
        {
            foreach (var visited in visitedAtTime)
                if (visited.CompareTo(candidate) == 0) return true;
            return false;
        }

        private void Resolve(in MeleeCandidate candidate, long tick, int index)
        {
            var run = candidate.Run;
            var key = candidate.Key;
            MeleeActorRead source = default;
            string sourceRegion;
            Vector3 sourcePosition;
            MeleeImpactProfile profile;
            float damage, impact;
            if (run != null)
            {
                if (actors[key.Execution.Driver].Run != run || !participation.Owns(key.Execution) ||
                    StringComparer.Ordinal.Equals(run.StoppedWindow, key.WindowId) || run.Impacts.Contains(key) ||
                    attemptedGuards.Contains(key) ||
                    !TryRead(key.Execution.Driver, out source) || !StillValid(run, source)) return;
                if (key.Recipient.HasValue && !run.Recipients.Contains(key.Recipient.Value) &&
                    run.Recipients.Count >= run.Move.MaxRecipients) return;
                profile = run.Move.Impact;
                damage = Math.Max(0, profile.Damage + run.DamageBonus);
                impact = profile.Impact;
                (sourceRegion, sourcePosition) = (source.Pose.RegionId, source.Pose.Position);
            }
            else
            {
                var landing = candidate.Landing.Value;
                if (landingReceipts.ContainsKey(key) || !definitions.TryLanding(landing.LandingProfileId, out var definition) ||
                    !bindings.TryReadReleaseSource(landing, out sourceRegion, out sourcePosition) ||
                    string.IsNullOrWhiteSpace(sourceRegion) || !Finite(sourcePosition)) return;
                profile = definition.Impact;
                (damage, impact) = MeleeRules.Landing(landing.NormalSpeedMps, definition.SafeSpeed,
                    definition.HpFactor, definition.ImpactFactor);
            }

            ContactRead contact = candidate.Contact;
            if (contact.Kind == ContactKind.Blocker)
            {
                run.StoppedWindow = key.WindowId;
                var status = world.TryCommit(key, contact, (tick, source.Revision, 0, 0, 0, null, null, null), out _);
                if (status is HitCommitStatus.Committed or HitCommitStatus.AlreadyCommitted)
                {
                    run.Impacts.Add(key);
                    if (status == HitCommitStatus.Committed) stagedHits.Add(new HitResolved(key, tick, ImpactKind.World,
                        contact, sourceRegion, Position(sourcePosition), default, default, ReactionKind.None, false, null));
                }
                return;
            }

            var recipient = key.Recipient.Value;
            if (!actors.TryGetValue(recipient, out var actor) || !TryRead(recipient, out var target) ||
                target.Hp <= 0 || (run == null && (!target.Grounded || target.Support <= 0))) return;
            actor.SetBalanceCap(target.Pose.StanceFactor, target.FunctionalSupport);

            ImpactKind kind = ImpactKind.Landed;
            float spend = 0;
            bool body = contact.Kind != ContactKind.Guard;
            string guardSurface = null;
            if (!body)
            {
                if (!ResolveGuard(actor, target, profile, contact, tick, out var guarded)) return;
                attemptedGuards.Add(key);
                (kind, spend) = (guarded.kind, guarded.spend);
                damage *= guarded.damage;
                impact *= guarded.impact;
                guardSurface = contact.SurfaceId;
                if (kind != ImpactKind.Parried && (damage > 0 || impact > 0))
                {
                    string transfer = actor.Guard.Value.profile.TransferPartId;
                    if (transfer != null && profile.Channel == MeleeChannel.Blunt && target.Pose.Exact &&
                        StringComparer.Ordinal.Equals(transfer, contact.PartId))
                    {
                        contact = WithContact(contact, ContactKind.Part, transfer, guardSurface);
                        body = true;
                    }
                    else body = FindBody(index, candidate, target.Pose.Exact, out contact);
                }
                if (!body)
                {
                    contact = candidate.Contact;
                    damage = 0;
                    impact = 0;
                }
            }

            bool exact = body && contact.Kind == ContactKind.Part;
            MeleePartRules partRules = default;
            float condition = 0;
            if (body)
            {
                if (target.Pose.Exact != exact) return;
                bool coverable = true;
                float multiplier = target.Pose.WholeBodyMultiplier;
                if (exact)
                {
                    if (!world.TryReadPart(recipient, target.Revision, contact.PartId, out var part) || !part.exact ||
                        !MeleeRules.Unit(part.condition01) || !(part.multiplier >= 0 && part.multiplier <= 3) ||
                        !bindings.TryReadPartRules(recipient, target.Revision, contact.PartId, out partRules) ||
                        partRules.InjuryCapacity <= 0) return;
                    (condition, multiplier, coverable) = (part.condition01, part.multiplier, part.coverable);
                }
                damage *= multiplier;
                string surface = !exact ? target.Pose.WholeBodySurfaceId : contact.SurfaceId;
                if (coverable && !ApplyCoverage(recipient, target, contact, exact, profile.Channel,
                    ref damage, ref impact, ref surface)) return;
                contact = WithContact(contact, contact.Kind, contact.PartId, guardSurface ?? surface);
            }
            if (!MeleeRules.Nonnegative(damage) || !MeleeRules.Nonnegative(impact)) return;

            string subdual = null;
            if (profile.SubdualEffectId != null && body)
            {
                if (exact && partRules.Subduable && impact >= profile.SubdualImpact && target.Hp >= profile.SubdualFloor)
                {
                    subdual = profile.SubdualEffectId;
                    damage = Math.Min(damage, target.Hp - profile.SubdualFloor);
                }
                else damage = profile.SubdualFailureHp;
            }
            damage = Math.Min(damage, target.Hp);
            var statusHit = Commit(key, contact, tick, source.Revision, target, partRules, condition, damage, subdual,
                out var receipt);
            if (statusHit == HitCommitStatus.Rejected && subdual != null)
            {
                if (!TryRead(recipient, out var freshTarget) || freshTarget.Revision != target.Revision ||
                    (run != null && (!TryRead(key.Execution.Driver, out var freshSource) ||
                    freshSource.Revision != source.Revision || !StillValid(run, freshSource)))) return;
                damage = Math.Min(profile.SubdualFailureHp, target.Hp);
                subdual = null;
                statusHit = Commit(key, contact, tick, source.Revision, target, partRules, condition, damage, null,
                    out receipt);
            }
            if (statusHit != HitCommitStatus.Committed && statusHit != HitCommitStatus.AlreadyCommitted) return;
            if (run != null)
            {
                run.Impacts.Add(key);
                run.Recipients.Add(recipient);
                if (run.Move.StopOnRecipient) run.StoppedWindow = key.WindowId;
            }
            if (statusHit == HitCommitStatus.AlreadyCommitted)
            {
                if (run == null) landingReceipts.Add(key, null);
                return;
            }
            if (!MeleeRules.Nonnegative(receipt.appliedHp) || receipt.appliedHp > damage ||
                !MeleeRules.Nonnegative(receipt.remainingHp) || receipt.remainingHp > target.Hp ||
                receipt.subdued != (subdual != null) ||
                (receipt.subdued && receipt.remainingHp < profile.SubdualFloor))
                throw new InvalidOperationException("C07 received an incoherent committed health receipt.");

            actor.Spend(spend, tick);
            if (kind == ImpactKind.GuardBroken || (spend > 0 && actor.Stamina <= 0)) LowerGuard(actor);
            float load = MeleeRules.BalanceLoad(impact, actor.Profile.ReferenceMass, target.Mass, target.Support,
                (float)(actor.Stamina / actor.Profile.Stamina));
            if (!MeleeRules.Nonnegative(load)) throw new InvalidOperationException("Nonfinite committed balance load.");
            actor.Balance = Math.Max(0, actor.Balance - load);
            if (load > 0) actor.BalanceReady = tick + Math.Max(1, actor.Profile.BalanceDelay);
            ReactionKind reaction = MeleeRules.Reaction(receipt.remainingHp, target.Pose.LostSupport,
                profile.CanKnockdown, exact && partRules.Stunnable, impact, load, (float)actor.Balance, actor.Profile);
            ApplyReaction(actor, reaction, tick);
            if (kind == ImpactKind.Parried && run != null) ApplyReaction(actors[key.Execution.Driver], ReactionKind.Stagger, tick);

            var factContact = candidate.Contact.Kind == ContactKind.Guard ? candidate.Contact : contact;
            var hit = new HitResolved(key, tick, kind, factContact, sourceRegion, Position(sourcePosition),
                (receipt.appliedHp, receipt.remainingHp), (impact, load), reaction, receipt.subdued, receipt.releasedEntry);
            if (run == null) landingReceipts.Add(key, hit);
            stagedHits.Add(hit);
        }

        private HitCommitStatus Commit(in ImpactKey key, in ContactRead contact, long tick, long sourceRevision,
            in MeleeActorRead target, in MeleePartRules part, float condition, float damage, string subdual,
            out (float appliedHp, float remainingHp, bool subdued, Guid? releasedEntry) receipt)
        {
            receipt = default;
            Guid? release = null;
            if (part.ReleaseSocketId != null && condition > part.GripThreshold &&
                MeleeRules.PartCondition(condition, damage, part.InjuryCapacity) <= part.GripThreshold)
            {
                if (!world.TryReadGrip(key.Recipient.Value, target.Revision, part.ReleaseSocketId, out var grip))
                    return HitCommitStatus.Unavailable;
                if (grip.entryId != Guid.Empty) release = grip.entryId;
            }
            return world.TryCommit(key, contact, (tick, sourceRevision, target.Revision, damage, part.InjuryCapacity,
                subdual, release.HasValue ? part.ReleaseSocketId : null, release), out receipt);
        }

        private bool ResolveGuard(MeleeActorState actor, in MeleeActorRead target, MeleeImpactProfile profile,
            in ContactRead contact, long tick, out (ImpactKind kind, float spend, float damage, float impact) resolution)
        {
            resolution = default;
            if (actor.Guard is not { } guard || !target.CanAct || !target.Grounded || target.Support <= 0 ||
                target.Pose.Held || target.Pose.Holding ||
                !participation.Owns(guard.lease) || (guard.profile.Channels & profile.Channel) == 0 ||
                !bindings.TryBindGuard(actor.Actor, target.Revision, guard.profile) ||
                !TryGrip(actor.Actor, target.Revision, guard.profile.GripSocketId, out Guid grip) || grip != guard.grip)
                return false;

            Vector3 direction = SourceDirection(contact);
            Vector3 forward = RotateYaw(Vector3.forward, target.Pose.Yaw);
            if (direction.sqrMagnitude == 0 || Vector3.Dot(forward, direction.normalized) < guard.profile.ArcDot)
                return false;
            resolution = guard.profile.Resolve(tick - guard.start, profile.Parryable, (float)actor.Stamina, profile.Impact);
            return true;
        }

        private bool FindBody(int index, in MeleeCandidate guard, bool exact, out ContactRead body)
        {
            for (int i = index + 1; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (candidate.Run != guard.Run) continue;
                if (candidate.Contact.Kind == ContactKind.Blocker) break;
                if (candidate.Key.Equals(guard.Key) &&
                    candidate.Contact.Kind == (exact ? ContactKind.Part : ContactKind.WholeBody))
                {
                    body = candidate.Contact;
                    return true;
                }
            }
            body = default;
            return false;
        }

        private bool ApplyCoverage(in SubjectRef actor, in MeleeActorRead target, in ContactRead contact, bool exact,
            MeleeChannel channel, ref float damage, ref float impact, ref string surface)
        {
            coverage.Clear();
            if (world.CollectCoverage(actor, target.Revision, contact, coverage) != ContactQuery.Complete) return false;
            coverage.Sort(CompareCoverage);
            coveredEntries.Clear();
            Vector3 local = RotateYaw(SourceDirection(contact), -target.Pose.Yaw);
            float? azimuth = local.x * local.x + local.z * local.z > 1e-10f ?
                Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg : null;
            foreach (var row in coverage)
            {
                if (row.entryId == Guid.Empty || !definitions.TryCoverage(row.coverageId, out var definition)) return false;
                if (!definition.Covers(contact.PartId, exact, azimuth)) continue;
                if (coveredEntries.TryGetValue(row.entryId, out var selected))
                {
                    if (selected.layer == row.layer && !StringComparer.Ordinal.Equals(selected.id, row.coverageId))
                        return false;
                    continue;
                }
                coveredEntries.Add(row.entryId, (row.coverageId, row.layer));
                if (coveredEntries.Count == 1) surface = definition.SurfaceId;
                var factors = definition.Transmission(channel);
                damage *= factors.damage;
                impact *= factors.impact;
            }
            return true;
        }

        private void Regen(MeleeActorState actor, long tick)
        {
            if (!TryRead(actor.Actor, out var read)) return;
            actor.SetBalanceCap(read.Pose.StanceFactor, read.FunctionalSupport);
            if (CanRegen(actor, read)) actor.Regen(tick, tick);
        }

        private static bool CanRegen(MeleeActorState actor, in MeleeActorRead read) =>
            read.CanAct && read.Hp > 0 && read.Grounded && read.Support > 0 && read.Pose.FreeMovement &&
            !read.Pose.Held && !read.Pose.Holding && actor.Run == null && !actor.Guard.HasValue &&
            actor.Reaction == ReactionKind.None;

        private bool StillValid(MeleeRun run, in MeleeActorRead read) =>
            read.CanAct && read.Hp > 0 && read.Grounded && read.Support > 0 && !read.Pose.Held &&
            !read.Pose.Holding && participation.Owns(run.Intent.Execution) &&
            bindings.TryBindMove(run.Intent.Driver, read.Revision, run.Move, out var track, out _) &&
            ReferenceEquals(track, run.Track) &&
            TryGrip(run.Intent.Driver, read.Revision, run.Move.GripSocketId, out Guid grip) && grip == run.Grip;

        private bool TryGrip(in SubjectRef actor, long revision, string socket, out Guid entry)
        {
            entry = Guid.Empty;
            if (socket == null) return true;
            if (!world.TryReadGrip(actor, revision, socket, out var grip) || !grip.usable) return false;
            entry = grip.entryId;
            return true;
        }

        private bool TryRead(in SubjectRef actor, out MeleeActorRead read)
        {
            read = default;
            if (!world.TryRead(actor, out var data) || !bindings.TryReadPose(actor, data.revision, out var pose) ||
                !MeleeRules.Nonnegative(data.hp) || !(data.massKg > 0 && float.IsFinite(data.massKg)) ||
                !MeleeRules.Unit(data.support01) || !MeleeRules.Nonnegative(data.load01) ||
                !MeleeRules.Unit(data.functionalSupport01) || !MeleeRules.Unit(pose.StanceFactor) ||
                !(pose.WholeBodyMultiplier >= 0 && pose.WholeBodyMultiplier <= 3) ||
                string.IsNullOrWhiteSpace(pose.RegionId) || !Finite(pose.Position) || !float.IsFinite(pose.Yaw))
                return false;
            read = new MeleeActorRead(data.revision, data.poseId, data.hp, data.massKg, data.support01, data.load01,
                data.functionalSupport01, data.canAct, data.grounded, pose);
            return true;
        }

        private void ApplyReaction(MeleeActorState actor, ReactionKind reaction, long tick)
        {
            if (reaction <= actor.Reaction) return;
            actor.Reaction = reaction;
            actor.ReactionUntil = actor.Profile.ReactionEnd(reaction, tick);
            if (reaction < ReactionKind.Stagger) return;
            EndRun(actor, tick, true);
            LowerGuard(actor);
            actor.Buffered = null;
        }

        private void LowerGuard(MeleeActorState actor)
        {
            if (actor.Guard is not { } guard) return;
            participation.Release(guard.lease);
            actor.Guard = null;
        }

        private void EndRun(MeleeActorState actor, long tick, bool interrupted)
        {
            if (actor.Run is not { } run) return;
            participation.Release(run.Intent.Execution);
            actor.Run = null;
            Phase(run, interrupted ? MeleePhase.Interrupt : MeleePhase.Finished, tick);
            if (interrupted) actor.Buffered = null;
        }

        private void Phase(MeleeRun run, MeleePhase phase, long tick)
        {
            run.Phase = phase;
            stagedPhases.Add((run.Intent.Execution, run.Move.Id, ++run.PhaseSequence, phase, tick, run.EndOf(phase)));
        }

        private static bool SameIntent(in MeleeIntent a, in MeleeIntent b) =>
            a.Execution.Equals(b.Execution) && a.Tick == b.Tick && a.Kind == b.Kind &&
            StringComparer.Ordinal.Equals(a.DefinitionId, b.DefinitionId) && a.Control.Equals(b.Control) &&
            Nullable.Equals(a.TargetHint, b.TargetHint);

        private static bool ValidContact(in ContactRead contact) =>
            !string.IsNullOrWhiteSpace(contact.RegionId) && !string.IsNullOrWhiteSpace(contact.FeatureId) &&
            Finite(new Vector3(contact.Point.x, contact.Point.y, contact.Point.z)) && Finite(SourceDirection(contact)) &&
            (contact.Kind == ContactKind.Blocker ? !contact.Recipient.HasValue :
                (contact.Kind is ContactKind.Guard or ContactKind.Part or ContactKind.WholeBody) &&
                contact.Recipient.HasValue && MeleeRules.Agent(contact.Recipient.Value) &&
                (contact.Kind != ContactKind.Part || !string.IsNullOrWhiteSpace(contact.PartId)));

        private static bool ValidPhysicalKey(in ActionEffectKey key) =>
            MeleeRules.Agent(key.Execution.Driver) && key.Execution.Number > 0 && key.Ordinal >= 0 &&
            !string.IsNullOrWhiteSpace(key.EffectId) &&
            (!key.Recipient.HasValue || MeleeRules.Agent(key.Recipient.Value));

        private static ContactRead WithContact(in ContactRead contact, ContactKind kind, string part, string surface) =>
            new(contact.Recipient, kind, contact.TimeOfImpact, contact.Priority, contact.RegionId,
                contact.FeatureId, part, surface, contact.Point, contact.Incoming);

        private static Vector3 SourceDirection(in ContactRead contact) =>
            new(-contact.Incoming.x, -contact.Incoming.y, -contact.Incoming.z);
        private static Vector3 RotateYaw(Vector3 value, float yaw)
        {
            double radians = yaw * (Math.PI / 180);
            float sin = (float)Math.Sin(radians);
            float cos = (float)Math.Cos(radians);
            return new Vector3(value.x * cos + value.z * sin, value.y, value.z * cos - value.x * sin);
        }
        private static (float, float, float) Position(Vector3 v) => (v.x, v.y, v.z);
        private static bool Finite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
        private static int CompareActors(MeleeActorState a, MeleeActorState b) => MeleeRules.CompareSubject(a.Actor, b.Actor);

        private static int CompareCoverage((Guid entryId, string coverageId, int layer) a,
            (Guid entryId, string coverageId, int layer) b)
        {
            int layer = b.layer.CompareTo(a.layer);
            if (layer != 0) return layer;
            int entry = a.entryId.CompareTo(b.entryId);
            return entry != 0 ? entry : StringComparer.Ordinal.Compare(a.coverageId, b.coverageId);
        }

        private static int CompareReceipts(MeleeReceiptSave a, MeleeReceiptSave b)
        {
            int driver = MeleeRules.CompareSubject(a.Key.Execution.Driver, b.Key.Execution.Driver);
            if (driver != 0) return driver;
            int execution = a.ExecutionNumber.CompareTo(b.ExecutionNumber);
            if (execution != 0) return execution;
            int recipient = MeleeRules.CompareSubject(a.Key.Recipient, b.Key.Recipient);
            return recipient != 0 ? recipient : StringComparer.Ordinal.Compare(a.WindowId, b.WindowId);
        }

        private static int ComparePhysicalCosts(MeleePhysicalCostSave a, MeleePhysicalCostSave b)
        {
            int driver = MeleeRules.CompareSubject(a.Key.Execution.Driver, b.Key.Execution.Driver);
            if (driver != 0) return driver;
            int execution = a.ExecutionNumber.CompareTo(b.ExecutionNumber);
            if (execution != 0) return execution;
            int recipient = MeleeRules.CompareSubject(a.Key.Recipient, b.Key.Recipient);
            if (recipient != 0) return recipient;
            int effect = StringComparer.Ordinal.Compare(a.EffectId, b.EffectId);
            return effect != 0 ? effect : a.Ordinal.CompareTo(b.Ordinal);
        }
    }
}
