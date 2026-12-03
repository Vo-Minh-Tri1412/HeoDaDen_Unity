using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.TitanBehaviour;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;
using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost : ITitanWorld
    {
        private const string EggScentKind = "titan-egg-scent";
        private TitanBehaviourSystem titanBehaviour;
        private AgentArchetype titanPrototype;
        private AgentRecord titanActor;
        private PerceptionProfile titanScentProfile;
        private long eggTraceCreated;
        private string eggTraceId;
        private AgentWorldPoint? titanFreshScent;

        private void BindTitanScent()
        {
            if (routines == null) return;
            // TODO(author): prototype drives for SD4's nest and scent intents.
            titanPrototype = ScriptableObject.CreateInstance<AgentArchetype>();
            var schedule = new AgentScheduleProfile
            {
                near = new AgentCadence(1, 1), far = AgentScheduleProfile.Default.far,
                unloaded = AgentScheduleProfile.Default.unloaded
            };
            var profile = new TitanDefinition("sandbox-titan", schedule, 0, tuning.lureRange, tuning.sandboxPursuitRange,
                120, 60, "the-blue.strike", "titan-threat", .25f, .1f,
                new[]
                {
                    new TitanIntentDefinition("wait", TitanTask.Wait, null, null, null, false, Score(.1f)),
                    new TitanIntentDefinition("follow-egg", TitanTask.Investigate, TitanMemoryKind.EggScent,
                        null, null, false, Score(.7f)),
                    new TitanIntentDefinition("return-egg", TitanTask.ReturnToNest, TitanMemoryKind.Nest,
                        null, null, true, Score(1))
                }, new[] { Vector2.zero, Vector2.right * .5f, Vector2.up * .5f },
                new[] { new KeyValuePair<string, TitanMemoryKind>(EggScentKind, TitanMemoryKind.EggScent) });
            var id = new AgentId(titanSubject.InstanceId);
            titanActor = new AgentRecord(id, profile.Id) { regionId = Session.TraceRegion, position = Session.Data.titan };
            titanScentProfile = BuildSightProfile(new AgentSenses { scentThreshold = .001f },
                Mathf.Max(1, Mathf.CeilToInt(tuning.sandboxSearchSeconds * SimulationClock.TicksPerSecond)));
            titanBehaviour = new TitanBehaviourSystem(titanActor, titanPrototype, profile, this, routines,
                new TitanState
                {
                    Mother = titanSubject, Version = TitanBehaviourSystem.SectionVersion, Egg = SandboxEggIdentity,
                    DefinitionId = profile.Id, Tick = AgentTick,
                    Memory = new[] { new TitanMemory { ObservationId = "titan-nest", Kind = TitanMemoryKind.Nest,
                        Region = AgentPoint(tuning.sandboxNest), Observed = 0, Expires = long.MaxValue, Confidence = 1 } }
                });
        }

        private static TitanUtilityTerm Score(float amount) =>
            new(TitanDrive.Constant, 1, AnimationCurve.Linear(0, amount, 1, amount));

        private Vector3? StepTitanScent()
        {
            if (titanBehaviour == null || !Session.IsField || Session.Data.titanHp <= 0) return null;
            long tick = AgentTick;
            var point = Session.Data.titan;
            titanActor.position = point;
            titanFreshScent = null;
            if (Session.TryEggPosition(out var egg) && Session.Expedition.Scent > 0)
            {
                if (!Session.TraceField.IsActive(eggTraceId, tick))
                {
                    eggTraceCreated = tick;
                    eggTraceId = EggScentKind + ":" + tick;
                }
                float range = tuning.lureRange * Session.Expedition.Scent;
                var location = AgentPoint(egg);
                var trace = new AgentTrace(eggTraceId, EggScentKind, location, default, eggTraceCreated, tick,
                    tick + 2, StimulusChannel.Scent, 1, range, 0);
                Session.TraceField.TryPublish(trace, allowSameTickRefresh: true);
                float distance = Vector3.ProjectOnPlane(egg - point, Vector3.up).magnitude;
                missionPerception.SenseTrace(titanSubject, new AgentTraceCandidate(trace, distance, range), tick);
                if (missionPerception.TryReadTraceEstimate(titanSubject, eggTraceId, tick, out var sample) && sample.SampleTick == tick)
                {
                    titanFreshScent = sample.Location;
                    var fact = new AgentEvidence(sample.ObservationId, AgentEvidenceKind.IndirectClue, EggScentKind,
                        titanActor.Id, default, sample.Location, sample.UncertaintyMeters, sample.Channel,
                        sample.Confidence01, sample.SampleTick, sample.ExpiresTick);
                    if (!titanBehaviour.RefreshEggScent(titanSubject, sample, tick))
                        titanBehaviour.Observe(titanSubject, fact, tick);
                }
            }
            else if (eggTraceId != null)
            {
                Session.TraceField.TryRemove(eggTraceId, tick);
                eggTraceId = null;
            }
            var due = titanBehaviour.Poll(tick, AgentDetail.Near);
            titanBehaviour.Step(tick, due, new RoutineTime(tick, routineDay, sandbox.WorldHour));
            var decision = titanBehaviour.Decision;
            return decision.Task is TitanTask.Investigate or TitanTask.ReturnToNest ? decision.Target?.Position : null;
        }

        bool ITitanWorld.HasCapability(in SubjectRef mother, string capabilityId) => false;
        bool ITitanWorld.PartUsable(in SubjectRef mother, string partId) => false;
        bool ITitanWorld.Carries(in SubjectRef mother, Guid egg) => egg == SandboxEggIdentity &&
            Session.Data.sandbox.eggOwner == Runtime.SandboxEggOwner.TheBlue;
        bool ITitanWorld.CanExecute(in SubjectRef mother, in TitanDecision decision, long tick) =>
            decision.Task != TitanTask.ReturnToNest || Session.Data.sandbox.eggOwner == Runtime.SandboxEggOwner.TheBlue;
        bool ITitanWorld.MatchesEggScent(in SubjectRef mother, Guid egg, in AgentEvidence evidence) =>
            egg == SandboxEggIdentity && evidence.EvidenceTypeId == EggScentKind;
        bool ITitanWorld.CanStrike(in SubjectRef mother, in SubjectRef target, string definitionId, long tick) => false;
        ActionExecutionId ITitanWorld.AllocateStrike(in SubjectRef mother) => new(mother, ++sessionExecution);
        MeleeAdmission ITitanWorld.SubmitStrike(in MeleeIntent intent) => MeleeAdmission.Unavailable;
        void ITitanWorld.CancelStrike(in ActionExecutionId execution, long tick) { }
    }
}
