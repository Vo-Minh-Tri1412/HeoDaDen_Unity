using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;
using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.TitanBehaviour
{
    public sealed class TitanBehaviourSystem
    {
        public const int SectionVersion = 1;
        private readonly AgentRecord actor;
        private readonly AgentArchetype archetype;
        private readonly TitanDefinition profile;
        private readonly ITitanWorld world;
        private readonly IAgentRoutine routine;
        private readonly Dictionary<string, TitanMemory> memory = new(StringComparer.Ordinal);
        private readonly HashSet<ImpactKey> impacts = new();
        private readonly List<string> expired = new();
        private readonly AgentUtilityCandidate[] candidates;
        private readonly TitanDecision[] decisions;
        private TitanState state;

        public TitanDecision Decision { get; private set; }

        public TitanBehaviourSystem(AgentRecord actor, AgentArchetype archetype, TitanDefinition profile,
            ITitanWorld world, IAgentRoutine routine, in TitanState saved)
        {
            this.actor = actor ?? throw new ArgumentNullException(nameof(actor));
            this.archetype = archetype ? archetype : throw new ArgumentNullException(nameof(archetype));
            this.profile = profile ?? throw new ArgumentNullException(nameof(profile));
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            this.routine = routine ?? throw new ArgumentNullException(nameof(routine));
            if (saved.Version != SectionVersion || saved.Memory == null || saved.Mother.Kind != SubjectKind.Agent ||
                saved.Mother.InstanceId != actor.Id.Value ||
                saved.Mother.Generation < 0 || saved.DefinitionId != profile.Id || saved.Egg == Guid.Empty ||
                saved.Tick < 0 || saved.StrikeReadyTick < 0 || !(saved.Curiosity >= 0 && saved.Curiosity <= 1) ||
                !KnowsIntent(saved.IntentId) || !KnowsIntent(saved.PriorIntentId) ||
                saved.Threat is { } threat && (threat.Kind != SubjectKind.Agent || threat.Generation < 0 ||
                    string.IsNullOrWhiteSpace(threat.InstanceId) || saved.ThreatExpires < 0) ||
                saved.Strike is { } strike && (!strike.Driver.Equals(saved.Mother) || strike.Number < 0))
                throw new ArgumentException("Invalid Titan state.");

            state = saved;
            state.Memory = null;
            state.Impacts = null;
            // A prepared checkpoint leaves windup to Melee's cancellation plan and retains the cooldown.
            state.Strike = null;
            candidates = new AgentUtilityCandidate[profile.Intents.Length];
            decisions = new TitanDecision[candidates.Length];
            int nests = 0;
            foreach (var row in saved.Memory)
            {
                if (!ValidMemory(row) || row.Observed > saved.Tick || !memory.TryAdd(row.ObservationId, row))
                    throw new ArgumentException("Invalid Titan memory.");
                if (row.Kind == TitanMemoryKind.Nest) nests++;
            }
            if (nests != 1) throw new ArgumentException("Titan needs exactly one known nest.");
            if (saved.Threat.HasValue && (saved.ThreatObservationId == null ||
                !memory.TryGetValue(saved.ThreatObservationId, out var threatMemory) ||
                threatMemory.Kind != TitanMemoryKind.Danger))
                throw new ArgumentException("Titan target requires a corresponding threat observation.");
            if (saved.Impacts == null) return;
            foreach (var key in saved.Impacts)
                if (!Nullable.Equals(key.Recipient, state.Mother) || !impacts.Add(key))
                    throw new ArgumentException("Invalid Titan injury receipt.");
        }

        public TitanState Capture()
        {
            var saved = state;
            saved.Memory = new TitanMemory[memory.Count];
            saved.Impacts = new ImpactKey[impacts.Count];
            memory.Values.CopyTo(saved.Memory, 0);
            Array.Sort(saved.Memory, (a, b) => StringComparer.Ordinal.Compare(a.ObservationId, b.ObservationId));
            impacts.CopyTo(saved.Impacts);
            return saved;
        }

        // The composition root binds the C04 Observed feed to the current observer incarnation.
        public bool Observe(in SubjectRef observer, in AgentEvidence evidence, long tick, SubjectRef? recognized = null)
        {
            if (!observer.Equals(state.Mother) || !IsCurrentEvidence(evidence, tick) ||
                !profile.Classify(evidence.EvidenceTypeId, out var kind) ||
                kind == TitanMemoryKind.EggScent && (evidence.Kind != AgentEvidenceKind.IndirectClue ||
                    evidence.RecognizedSubject.IsValid || evidence.Channel != StimulusChannel.Scent ||
                    !world.MatchesEggScent(state.Mother, state.Egg, evidence)))
                return false;

            var row = new TitanMemory
            {
                ObservationId = evidence.ObservationId, Kind = kind, Region = evidence.Location,
                Radius = evidence.UncertaintyMeters, Confidence = evidence.Confidence01,
                Observed = evidence.ObservedTick, Expires = evidence.ExpiresTick
            };
            if (!RememberSensedRegion(row)) return false;
            if (recognized is { } subject && Nullable.Equals(state.Threat, subject) && IsDirect(evidence, subject))
            {
                var threat = row;
                threat.ObservationId = state.ThreatObservationId;
                threat.Kind = TitanMemoryKind.Danger;
                threat.Expires = Math.Min(row.Expires, checked(row.Observed + profile.ThreatTicks));
                if (row.ObservationId == threat.ObservationId)
                {
                    memory[threat.ObservationId] = threat;
                    state.ThreatExpires = threat.Expires;
                }
                else if (Remember(threat)) state.ThreatExpires = threat.Expires;
            }
            return true;
        }

        // A new estimate may move an already qualified egg clue without publishing another observation.
        public bool RefreshEggScent(in SubjectRef observer, in TraceEstimate estimate, long tick)
        {
            if (!observer.Equals(state.Mother) || estimate.Channel != StimulusChannel.Scent ||
                tick < state.Tick || estimate.SampleTick > tick || estimate.ExpiresTick <= tick ||
                estimate.ObservationId == null || !memory.TryGetValue(estimate.ObservationId, out var row) ||
                row.Kind != TitanMemoryKind.EggScent)
                return false;

            row.Region = estimate.Location;
            row.Radius = estimate.UncertaintyMeters;
            row.Confidence = estimate.Confidence01;
            row.Observed = estimate.SampleTick;
            row.Expires = estimate.ExpiresTick;
            row.CheckedLocations = 0;
            return RememberSensedRegion(row);
        }

        public bool ReceiveHit(string observationId, in HitResolved hit, SubjectRef? recognized,
            AgentEvidence? sourceEvidence)
        {
            if (hit.Tick < state.Tick || !Nullable.Equals(hit.Key.Recipient, state.Mother) ||
                hit.Health.appliedHp <= 0 && hit.Impact.impact <= 0 || hit.Health.remainingHp <= 0 ||
                impacts.Contains(hit.Key))
                return false;

            var contact = new AgentWorldPoint(hit.Contact.RegionId,
                new Vector3(hit.Contact.Point.x, hit.Contact.Point.y, hit.Contact.Point.z));
            bool direct = recognized is { Kind: SubjectKind.Agent } subject && sourceEvidence is { } sample &&
                subject.Equals(hit.Key.Execution.Driver) && IsCurrentEvidence(sample, hit.Tick) && IsDirect(sample, subject);
            bool hasContact = ValidPoint(contact);
            if (!hasContact && !direct) return false;

            long expires = checked(hit.Tick + profile.ThreatTicks);
            var row = new TitanMemory
            {
                ObservationId = observationId, Kind = TitanMemoryKind.Danger,
                Region = direct ? sourceEvidence.Value.Location : contact,
                Radius = direct ? sourceEvidence.Value.UncertaintyMeters : 0,
                Confidence = 1, Observed = hit.Tick, Expires = expires
            };
            if (!Remember(row)) return false;
            impacts.Add(hit.Key);
            if (direct)
            {
                state.Threat = recognized;
                state.ThreatObservationId = observationId;
                state.ThreatExpires = Math.Min(expires, sourceEvidence.Value.ExpiresTick);
            }
            if (!state.RoutineInterrupted)
            {
                state.PriorIntentId = state.IntentId;
                state.RoutineInterrupted = routine.TryInterrupt(actor.Id, profile.RoutineInterruptionId);
            }
            actor.nextEvaluateTick = hit.Tick;
            return true;
        }

        public AgentUpdate Poll(long tick, AgentDetail detail) => AgentScheduler.Poll(tick, actor, profile.Schedule, detail);

        // Pass Evaluate when the scheduler has admitted the decision phase, after processing its scan.
        public void Step(long tick, AgentUpdate due, in RoutineTime time)
        {
            if (tick < state.Tick) throw new ArgumentOutOfRangeException(nameof(tick));
            bool resting = Decision.Task == TitanTask.Rest;
            if (Decision.IntentId == null)
                foreach (var intent in profile.Intents)
                    if (intent.Id == state.IntentId) resting = intent.Task == TitanTask.Rest;
            actor.needs.Integrate(archetype, resting, (tick - state.Tick) * SimulationClock.StepSeconds);
            state.Tick = tick;

            if (state.Threat.HasValue && !CanPursue(tick))
            {
                // Keep an already measured impact region when direct sight expires.
                if (tick >= state.ThreatExpires)
                {
                    CancelCurrentStrike(tick);
                    state.Threat = null;
                    state.ThreatObservationId = null;
                    actor.nextEvaluateTick = tick;
                }
                else ForgetThreat(state.Threat.Value, tick);
                due |= AgentUpdate.Evaluate;
            }
            if (state.Strike.HasValue && state.Threat is { } target &&
                !world.CanStrike(state.Mother, target, profile.StrikeDefinitionId, tick))
                CancelCurrentStrike(tick);

            if ((due & AgentUpdate.Evaluate) != 0 || Decision.IntentId == null)
            {
                if (!FindMemory(TitanMemoryKind.Danger, tick, out _) && state.RoutineInterrupted)
                {
                    routine.TryResume(actor.Id, profile.RoutineInterruptionId);
                    state.RoutineInterrupted = false;
                    state.IntentId = state.PriorIntentId;
                    state.PriorIntentId = null;
                }
                Evaluate(tick);
                ExpireMemory(tick);
            }
            if (!state.RoutineInterrupted) routine.Step(actor.Id, time);
            if (Decision.Task == TitanTask.Confront && state.Threat is { } perceived) TryStrike(perceived, tick);
        }

        public bool CheckedLocation(string observationId, in AgentWorldPoint location)
        {
            if (observationId == null || !memory.TryGetValue(observationId, out var row) ||
                row.Kind == TitanMemoryKind.Nest || row.ConfidenceAt(state.Tick) <= 0 ||
                row.CheckedLocations >= profile.SearchOffsets.Length)
                return false;
            var selected = row.SearchPoint(profile.SearchOffsets[row.CheckedLocations]);
            if (location.RegionId != selected.RegionId || !location.Position.Equals(selected.Position)) return false;
            row.CheckedLocations++;
            memory[observationId] = row;
            state.Curiosity = Math.Max(0, state.Curiosity - profile.CuriosityRelief);
            actor.nextEvaluateTick = state.Tick;
            return true;
        }

        public void StrikeFinished(in ActionExecutionId execution)
        {
            if (Nullable.Equals(state.Strike, execution)) state.Strike = null;
        }

        public void ForgetThreat(in SubjectRef target, long tick)
        {
            if (!Nullable.Equals(state.Threat, target)) return;
            CancelCurrentStrike(tick);
            memory.Remove(state.ThreatObservationId);
            state.Threat = null;
            state.ThreatObservationId = null;
            actor.nextEvaluateTick = tick;
        }

        private void Evaluate(long tick)
        {
            bool carrying = world.Carries(state.Mother, state.Egg);
            float territory = TerritoryPressure(tick);
            int i = 0;
            bool canActWhileCarrying = false;
            foreach (var intent in profile.Intents)
            {
                bool legal = !carrying || intent.WhileCarrying || intent.Task == TitanTask.Wait;
                if (intent.Task == TitanTask.ReturnToNest && !carrying) legal = false;
                if (intent.CapabilityId != null && !world.HasCapability(state.Mother, intent.CapabilityId)) legal = false;
                if (intent.PartId != null && !world.PartUsable(state.Mother, intent.PartId)) legal = false;

                AgentWorldPoint? target = null;
                string observation = null;
                float confidence = 0;
                if (intent.TargetKind is { } kind)
                {
                    if (!FindMemory(kind, tick, out var row)) legal = false;
                    else
                    {
                        confidence = row.ConfidenceAt(tick);
                        target = row.SearchPoint(profile.SearchOffsets[row.CheckedLocations]);
                        observation = row.ObservationId;
                    }
                }

                var decision = new TitanDecision(intent.Id, intent.Task, observation, target);
                legal = legal && (intent.Task == TitanTask.Wait || world.CanExecute(state.Mother, decision, tick));
                canActWhileCarrying |= carrying && legal && intent.Task != TitanTask.Wait;
                float score = intent.Score(actor.needs, state.Curiosity, territory, confidence);
                candidates[i] = new AgentUtilityCandidate(intent.Id, score, legal);
                decisions[i++] = decision;
            }

            if (canActWhileCarrying)
                for (int j = 0; j < decisions.Length; j++)
                    if (decisions[j].Task == TitanTask.Wait)
                        candidates[j] = new AgentUtilityCandidate(decisions[j].IntentId, 0, false);

            string choice = AgentUtility.Select(candidates, state.IntentId, profile.SwitchMargin);
            foreach (var decision in decisions)
                if (decision.IntentId == choice)
                {
                    state.IntentId = choice;
                    Decision = decision;
                    return;
                }
        }

        private void TryStrike(in SubjectRef target, long tick)
        {
            if (state.Strike.HasValue || tick < state.StrikeReadyTick || actor.detail != AgentDetail.Near ||
                !world.CanStrike(state.Mother, target, profile.StrikeDefinitionId, tick)) return;
            var execution = world.AllocateStrike(state.Mother);
            if (!execution.Driver.Equals(state.Mother) || execution.Number < 0)
                throw new InvalidOperationException("Strike execution has the wrong owner.");

            var result = world.SubmitStrike(new MeleeIntent(execution, execution.Number, tick, MeleeIntentKind.Attack,
                profile.StrikeDefinitionId, default, target));
            if (result is MeleeAdmission.Accepted or MeleeAdmission.Buffered)
            {
                state.Strike = execution;
                state.StrikeReadyTick = checked(tick + profile.StrikeCooldownTicks);
            }
        }

        private void CancelCurrentStrike(long tick)
        {
            if (state.Strike is not { } execution) return;
            state.Strike = null;
            world.CancelStrike(execution, tick);
        }

        private bool CanPursue(long tick) => tick < state.ThreatExpires &&
            memory.TryGetValue(state.ThreatObservationId, out var row) && row.ConfidenceAt(tick) > 0 &&
            row.Region.RegionId == actor.regionId &&
            Vector3.Distance(row.Region.Position, actor.position) <= profile.PursuitMetres;

        private void ExpireMemory(long tick)
        {
            expired.Clear();
            foreach (var row in memory.Values)
                if (row.Expires <= tick) expired.Add(row.ObservationId);
            foreach (var id in expired) memory.Remove(id);
        }

        private float TerritoryPressure(long tick)
        {
            if (FindMemory(TitanMemoryKind.Nest, tick, out var nest) &&
                FindMemory(TitanMemoryKind.Intrusion, tick, out var intruder) &&
                nest.Region.RegionId == intruder.Region.RegionId)
                return intruder.ConfidenceAt(tick) *
                    Mathf.Clamp01(1 - Vector3.Distance(nest.Region.Position, intruder.Region.Position) / profile.TerritoryMetres);
            return 0;
        }

        private bool FindMemory(TitanMemoryKind kind, long tick, out TitanMemory best)
        {
            best = default;
            foreach (var row in memory.Values)
            {
                if (row.Kind != kind || row.CheckedLocations >= profile.SearchOffsets.Length || row.ConfidenceAt(tick) <= 0)
                    continue;
                if (best.ObservationId == null || row.Observed > best.Observed || row.Observed == best.Observed &&
                    StringComparer.Ordinal.Compare(row.ObservationId, best.ObservationId) < 0)
                    best = row;
            }
            return best.ObservationId != null;
        }

        private bool Remember(in TitanMemory row)
        {
            if (!ValidMemory(row) || memory.TryGetValue(row.ObservationId, out var former) &&
                (former.Kind != row.Kind || former.Observed >= row.Observed)) return false;
            memory[row.ObservationId] = row;
            return true;
        }

        private bool RememberSensedRegion(TitanMemory row)
        {
            bool sameRegion = memory.TryGetValue(row.ObservationId ?? string.Empty, out var former) &&
                former.ConfidenceAt(row.Observed) > 0 && former.Region.RegionId == row.Region.RegionId &&
                former.Region.Position.Equals(row.Region.Position) && former.Radius.Equals(row.Radius);
            if (sameRegion) row.CheckedLocations = former.CheckedLocations;
            if (!Remember(row)) return false;
            if (!sameRegion && row.Kind is (TitanMemoryKind.EggScent or TitanMemoryKind.Novelty))
                state.Curiosity = Math.Min(1, state.Curiosity + profile.CuriosityGain * row.Confidence);
            return true;
        }

        private bool IsCurrentEvidence(in AgentEvidence evidence, long tick) =>
            evidence.Observer.Equals(actor.Id) && evidence.ObservedTick >= 0 && evidence.ObservedTick <= tick &&
            tick >= state.Tick && evidence.ExpiresTick > tick;

        private static bool IsDirect(in AgentEvidence evidence, in SubjectRef subject) =>
            evidence.Kind == AgentEvidenceKind.ConfirmedSighting && evidence.Channel == StimulusChannel.Sight &&
            evidence.RecognizedSubject.Value == subject.InstanceId;

        private bool ValidMemory(in TitanMemory row) => !string.IsNullOrWhiteSpace(row.ObservationId) &&
            Enum.IsDefined(typeof(TitanMemoryKind), row.Kind) && ValidPoint(row.Region) &&
            float.IsFinite(row.Radius) && row.Radius >= 0 && row.Confidence > 0 && row.Confidence <= 1 &&
            row.Observed >= 0 && row.Expires > row.Observed && row.CheckedLocations >= 0 &&
            row.CheckedLocations <= profile.SearchOffsets.Length &&
            (row.Kind == TitanMemoryKind.Nest ? row.Expires == long.MaxValue && row.CheckedLocations == 0 :
                row.Expires < long.MaxValue);

        private bool KnowsIntent(string id)
        {
            if (id == null) return true;
            foreach (var intent in profile.Intents)
                if (intent.Id == id) return true;
            return false;
        }

        private static bool ValidPoint(in AgentWorldPoint point) => !string.IsNullOrWhiteSpace(point.RegionId) &&
            float.IsFinite(point.Position.x) && float.IsFinite(point.Position.y) && float.IsFinite(point.Position.z);
    }
}
