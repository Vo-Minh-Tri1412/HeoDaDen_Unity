using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.NpcReaction.Runtime;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost : IPerceptionWorld
    {
        private const int WitnessTraceLimit = 64;
        private const float PlayerNearDistance = 125;
        private static SubjectRef TravellerSubject => new(SubjectKind.Agent, PlayerAgentId.Value, 0);
        private static readonly SubjectRef EggSubject = new(SubjectKind.WorldObject, "the-blue-egg", 0);
        private readonly Dictionary<AgentId, MissionWitnessView> perceptionWitnesses = new();
        private readonly Dictionary<ReactionProfile, PerceptionProfile> perceptionProfiles = new();
        private readonly List<AgentTraceCandidate> witnessTraces = new(WitnessTraceLimit);
        private SubjectRef titanSubject;
        private AgentPerception missionPerception;
        private PerceptionProfile scoutPerceptionProfile;

        private void BindWitnessPerception()
        {
            titanSubject = new SubjectRef(SubjectKind.Agent, titanTarget.Identity, 0);
            perceptionWitnesses.Clear();
            foreach (var witness in witnesses)
            {
                perceptionWitnesses.Add(new AgentId(witness.Identity), witness);
                var reaction = witness.ReactionProfile;
                if (perceptionProfiles.ContainsKey(reaction)) continue;
                var senses = new AgentSenses
                {
                    sightRange = reaction.SightRange,
                    fieldOfView = reaction.FieldOfView,
                    identificationSeconds = reaction.RecognitionSeconds
                };
                perceptionProfiles.Add(reaction, BuildSightProfile(senses, Mathf.Max(1,
                    Mathf.CeilToInt(reaction.SightMemorySeconds * SimulationClock.TicksPerSecond))));
            }
            missionPerception = new AgentPerception(this, subject => new AgentId(subject.InstanceId),
                subject => subject.Equals(TravellerSubject) ? scoutPerceptionProfile :
                    subject.Equals(TabbySubject) ? tabbySight :
                    subject.Equals(titanSubject) ? titanScentProfile :
                    perceptionProfiles[PerceptionWitness(subject).ReactionProfile],
                (observer, subject) => observer.Equals(TravellerSubject) || observer.Equals(TabbySubject) ||
                    observer.Equals(titanSubject) ? AgentDetail.Near :
                    WitnessDetail(PerceptionWitness(observer), subject),
                (observer, subject) => !observer.Equals(TravellerSubject) && subject.Equals(titanSubject)
                    ? new SightEvidenceProfile("the-blue", new AgentId(subject.InstanceId), 0) : default);
            missionPerception.Observed += RouteWitnessObservation;
            missionPerception.SightEnded += EndWitnessSight;
        }

        // TODO(author): tune attention ramp, trace threshold and estimate precision on the patrol route.
        private static PerceptionProfile BuildSightProfile(in AgentSenses senses, int evidenceLifetime) =>
            new(senses, 180, new SightBand(0, 0, 180, 0), 8, 2, .05f, .02f, .1f, 0,
                SimulationClock.TicksPerSecond, SimulationClock.TicksPerSecond, evidenceLifetime, .02f, .5f, 4);

        private void PrepareScoutSight(float range, float fieldOfView)
        {
            if (scoutPerceptionProfile != null && scoutPerceptionProfile.Primary.RangeMeters == range &&
                scoutPerceptionProfile.Primary.HorizontalDegrees == fieldOfView) return;
            scoutPerceptionProfile = BuildSightProfile(new AgentSenses { sightRange = range, fieldOfView = fieldOfView }, 1);
        }

        private bool ScoutSees(in SubjectRef subject, long tick)
        {
            missionPerception.Scan(TravellerSubject, subject, tick, tick + 1);
            return missionPerception.TryReadSight(TravellerSubject, subject, tick, out var sight) &&
                sight.Status == SightStatus.Visible;
        }

        private void UnbindWitnessPerception()
        {
            if (missionPerception == null) return;
            missionPerception.Observed -= RouteWitnessObservation;
            missionPerception.SightEnded -= EndWitnessSight;
            missionPerception = null;
        }

        private void EndWitnessSight(AgentId observer, string track, long tick)
        {
            if (perceptionWitnesses.TryGetValue(observer, out var witness) && witness.PlayerSightTrack == track)
                EndPlayerTrack(witness, observer, tick);
        }

        private static SubjectRef WitnessSubject(MissionWitnessView witness) => new(SubjectKind.Agent, witness.Identity, 0);

        private MissionWitnessView PerceptionWitness(in SubjectRef subject) =>
            perceptionWitnesses[new AgentId(subject.InstanceId)];

        private AgentDetail WitnessDetail(MissionWitnessView witness, in SubjectRef subject)
        {
            if (!witness.CanObserve(Session)) return AgentDetail.Unloaded;
            if (subject.Equals(TravellerSubject) && (witness.transform.position - actor.transform.position).sqrMagnitude >=
                PlayerNearDistance * PlayerNearDistance) return AgentDetail.Far;
            return AgentDetail.Near;
        }

        internal bool WitnessHeardTrace(MissionWitnessView witness, string traceId) =>
            missionPerception.TryReadTraceEstimate(WitnessSubject(witness), traceId, AgentTick, out var estimate) &&
            estimate.Channel == StimulusChannel.Hearing;

        private bool WitnessSees(MissionWitnessView witness, in SubjectRef subject, long tick) =>
            missionPerception.TryReadSight(WitnessSubject(witness), subject, tick, out var sight) &&
            sight.Status == SightStatus.Visible;

        private void ScanWitnessWorld(MissionWitnessView witness)
        {
            double now = Session.Data.clock;
            if (!witness.TryBeginScan(Session)) return;
            using var sample = MissionWitnessView.ScanMarker.Auto();
            long tick = AgentTick;
            long lease = tick + witness.ScanIntervalTicks + 1;
            var observer = WitnessSubject(witness);
            if (witness.AtPost || witness.Objective == GuardObjective.Investigate)
                missionPerception.Scan(observer, titanSubject, tick, lease);

            var state = Session.Data.sandbox;
            if (state.EggOnGround && (!state.guardCheckedEgg ||
                (state.guardCheckedPosition - state.eggPosition).sqrMagnitude >= .36f) && witness.CanInvestigate(Session))
            {
                missionPerception.Scan(observer, EggSubject, tick, lease);
                if (WitnessSees(witness, EggSubject, tick))
                {
                    state.guardCheckedEgg = true;
                    state.guardCheckedPosition = state.eggPosition;
                    witness.Investigate(state.eggPosition, now);
                    bool companion = RelayInvestigation(witness, state.eggPosition, now);
                    Say(GameStrings.Get(companion ? "notice.guard_called_backup" : "notice.guard_inspecting"));
                }
            }

            foreach (var fact in Session.Data.witnesses)
            {
                if (fact.diedAt < 0 || fact.bodyFoundAt >= 0 || fact.id == witness.Identity) continue;
                var bodyId = SandboxInformation.BodyId(fact.id);
                var subject = new SubjectRef(SubjectKind.Body, bodyId, 0);
                missionPerception.Scan(observer, subject, tick, lease);
                if (!WitnessSees(witness, subject, tick) ||
                    !information.Bodies.TryGetBody(bodyId, out var body) ||
                    !information.DiscoverBody(body, witness.Identity, body.Location.Position)) continue;
                witness.Investigate(body.Location.Position, now);
                Say(GameStrings.Format("notice.witness_body", witness.Route.label));
                break;
            }

            witnessTraces.Clear();
            var query = new AgentTraceQuery(AgentPoint(witness.Eyes.position), float.MaxValue,
                StimulusChannel.Sight | StimulusChannel.Hearing | StimulusChannel.Scent, tick, WitnessTraceLimit);
            Session.TraceField.CollectCandidates(query, TraceQueryLane.Local, witnessTraces);
            Session.TraceField.CollectCandidates(query, TraceQueryLane.LongRange, witnessTraces);
            var witnessId = new AgentId(witness.Identity);
            foreach (var candidate in witnessTraces)
                if (!candidate.Trace.Source.Equals(witnessId))
                    missionPerception.SenseTrace(observer, candidate, tick);
        }

        private void RouteWitnessObservation(AgentEvidence fact)
        {
            if (!perceptionWitnesses.TryGetValue(fact.Observer, out var witness) || !witness.CanObserve(Session)) return;
            if (fact.Kind == AgentEvidenceKind.ConfirmedSighting && fact.RecognizedSubject.Value == titanSubject.InstanceId)
            {
                encounterMemory.RecordFirsthand(new AgentEncounter(fact.ObservationId, fact.Observer,
                    fact.RecognizedSubject, fact.Location, fact.ObservedTick, fact.ExpiresTick, fact.Confidence01, null));
                if (information == null) Session.Witness(witness.Identity);
                else information.ObserveTitan(witness.Identity, fact.Location.Position);
                return;
            }
            if (fact.Kind != AgentEvidenceKind.IndirectClue) return;
            if (burstTraceDefinition && fact.EvidenceTypeId == burstTraceDefinition.Id)
            {
                if (witness.CanInvestigate(Session)) witness.Investigate(fact.Location.Position, Session.Data.clock);
                return;
            }
            if (fact.EvidenceTypeId == BirdTrace)
            {
                if (witness.Route.Military && information?.CanFindMoreEvidence(witness.Identity) == true)
                    witness.Investigate(fact.Location.Position - Vector3.up * 8, Session.Data.clock);
                return;
            }
            if (fact.EvidenceTypeId == SandboxNoise)
            {
                if (witness.Route.Military && witness.AtPost && witness.CanInvestigate(Session) &&
                    fact.Confidence01 >= .55f)
                    appraisal.Investigate(fact.Observer, fact);
                return;
            }
            if (!Enum.TryParse<MissionClue>(fact.EvidenceTypeId, out var kind)) return;
            if (witness.AtPost && witness.CanInvestigate(Session) &&
                kind is MissionClue.Light or MissionClue.Smoke or MissionClue.Sound or MissionClue.Darkness)
            {
                appraisal.Investigate(fact.Observer, fact);
                if (witness.Physical?.gagged != true)
                    RelayInvestigation(witness, fact.Location.Position, Session.Data.clock);
            }
            Say(GameStrings.Format("notice.witness_clue", witness.Route.label, MissionWitnessView.ClueLabel(kind)));
        }

        SightStatus IPerceptionWorld.Sample(in SubjectRef observer, in SubjectRef subject, long tick,
            List<SightPoint> points, List<PerceivedSignal> candidateSignals, List<string> candidateDescriptionTags,
            out AgentWorldPoint observedPoint, out float motionGain, out bool sightSuppressed)
        {
            observedPoint = default;
            motionGain = 1;
            sightSuppressed = subject.Equals(TravellerSubject) && BurstConcealsTraveller;
            if (observer.Equals(TravellerSubject))
            {
                var target = subject.Equals(titanSubject) ? titanTarget : subject.Equals(EggSubject) ? sandboxEggTarget :
                    PerceptionWitness(subject).GetComponent<ReactionTarget>();
                return SampleReactionTarget(target, view.Camera.transform, blockers, scoutPerceptionProfile.Primary,
                    1, points, out observedPoint);
            }
            var witness = PerceptionWitness(observer);
            var band = perceptionProfiles[witness.ReactionProfile].Primary;
            if (subject.Equals(TravellerSubject))
            {
                if (recovering || !witness.CanReactToPlayer(Session)) return SightStatus.NotVisible;
                Vector3 feet = actor.transform.position;
                Vector3 point = feet + Vector3.up * .9f;
                bool casting = ReadCastQualifiers(tick) != null;
                bool quiet = sneaking && !casting;
                observedPoint = AgentPoint(feet);
                AddSightPoint(witness.Eyes, witness.OcclusionMask, band, point,
                    SightRangeScale(point) * (quiet ? .68f : 1), quiet ? .6f : 2.5f, points);
                candidateDescriptionTags.AddRange(casting ? CasterDescription : TravellerDescription);
                if (casting) candidateSignals.Add(perceivedCast[0]);
                bool appearsFrightened = false;
                if (acting?.TryReadSightCandidate(tick, out var reaction) == true)
                {
                    appearsFrightened = reaction.QualifierId == "frightened";
                    candidateSignals.Add(new PerceivedSignal(
                        new AgentSignalValue(reaction.SignalId, 1, new[] { reaction.QualifierId }), StimulusChannel.Sight));
                }
                if (!appearsFrightened && travellerWithTitanSignal &&
                    missionPerception.TryReadSight(observer, titanSubject, tick, out var titanSight) &&
                    titanSight.SampleTick == tick && titanSight.Status == SightStatus.Visible &&
                    titanSight.LastSeen is { } titanPoint &&
                    (titanPoint.Position - feet).sqrMagnitude <= travellerTitanRange * travellerTitanRange)
                    candidateSignals.Add(new PerceivedSignal(
                        new AgentSignalValue(travellerWithTitanSignal.Id, 1, null), StimulusChannel.Sight));
            }
            else if (subject.Kind == SubjectKind.Body)
            {
                if (information == null || !information.Bodies.TryGetBody(subject.InstanceId, out var body) ||
                    body.Disposition != BodyDisposition.AtRest || body.MaterialStateId == "concealed")
                    return SightStatus.NotVisible;
                observedPoint = body.Location;
                Vector3 point = body.Location.Position + Vector3.up * .3f;
                AddSightPoint(witness.Eyes, witness.OcclusionMask, band, point,
                    SightRangeScale(point) * SearchSightMultiplier(witness), 0, points);
            }
            else
            {
                var target = subject.Equals(titanSubject) ? titanTarget : sandboxEggTarget;
                float scale = subject.Equals(titanSubject) ? TitanSightRangeScale(witness) :
                    target ? .6f * field.VisibilityAt(target.transform.position) : 0;
                return SampleReactionTarget(target, witness.Eyes, witness.OcclusionMask, band, scale, points,
                    out observedPoint);
            }
            return SightStatus.Visible;
        }

        private float SightRangeScale(Vector3 point) => Session.LocalVisibility(point) * field.VisibilityAt(point);

        private float TitanSightRangeScale(MissionWitnessView witness) =>
            SightRangeScale(Session.Data.titan) * SearchSightMultiplier(witness);

        private float SearchSightMultiplier(MissionWitnessView witness) =>
            witness.Route.Military && Session.SearchActive ? tuning.searchSightMultiplier : 1;

        private SightStatus SampleReactionTarget(ReactionTarget target, Transform eyes, LayerMask occlusion,
            in SightBand band, float rangeScale, List<SightPoint> points, out AgentWorldPoint observedPoint)
        {
            observedPoint = default;
            if (!target || !target.isActiveAndEnabled) return SightStatus.NotVisible;
            observedPoint = AgentPoint(target.transform.position);
            for (int i = 0; i < target.SampleCount; i++)
            {
                var point = target.Sample(i);
                if (point && point.gameObject.activeInHierarchy)
                    AddSightPoint(eyes, occlusion, band, point.position, rangeScale, 0, points);
            }
            return SightStatus.Visible;
        }

        private void AddSightPoint(Transform eyes, LayerMask occlusion, in SightBand band, Vector3 point,
            float rangeScale, float closeRange, List<SightPoint> points)
        {
            Vector3 offset = point - eyes.position;
            float distance = offset.magnitude;
            float range = distance / Mathf.Max(.001f, rangeScale);
            float angle = distance <= closeRange ? 0 : Vector3.Angle(eyes.forward, offset);
            bool clear = distance > .001f && range <= band.RangeMeters && angle <= band.HorizontalDegrees * .5f &&
                ((MissionField)field).IsUnoccluded(eyes.position, point, occlusion);
            points.Add(new SightPoint(1, range, angle, 0, clear ? 1 : 0, 1, true));
        }

        bool IPerceptionWorld.TryReadTracePath(in SubjectRef observer, in AgentTraceCandidate candidate, long tick,
            out float channelGain01, out AgentWorldPoint estimate, out float uncertaintyMeters)
        {
            var trace = candidate.Trace;
            estimate = trace.Location;
            uncertaintyMeters = 0;
            channelGain01 = 1;
            if (observer.Equals(titanSubject)) return trace.Channels == StimulusChannel.Scent;
            if (observer.Equals(TabbySubject))
                return trace.Channels == StimulusChannel.Sight && ((MissionField)field).IsUnoccluded(
                    tabbyAvatar.position + Vector3.up * .65f, trace.Location.Position, blockers);
            var witness = PerceptionWitness(observer);
            if (trace.Channels == StimulusChannel.Scent) return true;
            if (trace.KindId is SandboxNoise or "sandbox.speech")
                return SampleAcousticTrace(trace, AgentPoint(witness.Eyes.position), tick,
                    out estimate, out uncertaintyMeters, out channelGain01);
            Vector3 point = trace.KindId == BirdTrace ? trace.Location.Position : trace.Location.Position + Vector3.up * .35f;
            if (trace.KindId == BirdTrace && Vector3.Angle(witness.Eyes.forward, point - witness.Eyes.position) >
                witness.ReactionProfile.FieldOfView * .5f) return false;
            bool clear = ((MissionField)field).IsUnoccluded(witness.Eyes.position, point, witness.OcclusionMask);
            if (!clear && trace.Channels != StimulusChannel.Hearing) return false;
            float rangeScale = trace.Channels == StimulusChannel.Hearing ? (clear ? 1 : .45f) :
                trace.KindId == nameof(MissionClue.Darkness) ? 1 : SightRangeScale(point);
            float original = 1 - candidate.DistanceMeters / candidate.EffectiveRangeMeters;
            float adjusted = 1 - candidate.DistanceMeters / Mathf.Max(.001f, candidate.EffectiveRangeMeters * rangeScale);
            channelGain01 = Mathf.Clamp01(adjusted / original);
            return channelGain01 > 0;
        }
    }
}
