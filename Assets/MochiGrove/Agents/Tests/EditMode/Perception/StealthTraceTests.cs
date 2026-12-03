using System.Collections.Generic;
using System.Linq;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static MochiGrove.Agents.Tests.EditMode.Perception.StealthPerceptionFixture;

namespace MochiGrove.Agents.Tests.EditMode.Perception
{
    public sealed class StealthTraceTests
    {
        [Test]
        public void OnlySupportedFootfallsReachTheTraceFieldAndUseAllIntensityGains()
        {
            Assert.That(StealthTraceRules.FootfallIntensity(false, 0.8f, 1.2f, 1.4f, 1.1f), Is.Zero);
            Assert.That(StealthTraceRules.FootfallIntensity(true, 0.8f, 0, 1.4f, 1.1f), Is.Zero);
            Assert.That(StealthTraceRules.FootfallIntensity(true, 0.8f, 1.2f, 1.4f, 1.1f),
                Is.EqualTo(1.4784f).Within(1e-6));

            var fixture = new StealthPerceptionFixture();
            var field = new AgentTraceField();
            var emitter = new StealthTraceEmitter(field);
            var owner = new AgentId(Target.InstanceId);
            var traceType = ScriptableObject.CreateInstance<AgentTraceDefinition>();
            try
            {
                using var serialized = new SerializedObject(traceType);
                serialized.FindProperty("id").stringValue = "fixture.impact";
                serialized.FindProperty("channels").intValue = (int)StimulusChannel.Hearing;
                serialized.FindProperty("rangeMeters").floatValue = 10;
                serialized.FindProperty("lifetimeTicks").intValue = 12;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var key = new ActionEffectKey(new ActionExecutionId(Target, 1), "impact", 0, null);
                var other = new ActionEffectKey(key.Execution, "impact", 1, null);
                float impact = StealthTraceRules.ImpactIntensity(0.5f, 1.2f, 0.2f);

                Assert.That(StealthTraceRules.ImpactIntensity(0.1f, 1.2f, 0.2f), Is.Zero);
                Assert.That(emitter.TryPublish(key, traceType, owner, fixture.World.Point, impact, 0, 1), Is.True);
                Assert.That(emitter.TryPublish(key, traceType, owner, fixture.World.Point, impact, 0, 2), Is.False);
                var loaded = new StealthTraceEmitter(field);
                Assert.That(loaded.TryRestoreCommittedIds(emitter.CaptureCommittedIds()), Is.True);
                Assert.That(loaded.TryPublish(key, traceType, owner, fixture.World.Point, impact, 0, 4), Is.False);
                Assert.That(loaded.TryPublish(other, traceType, owner, fixture.World.Point, impact, 0, 4), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(traceType);
            }
        }

        [Test]
        public void HearingUsesSourceCoverOnceAndKeepsDifferentListenersUncertain()
        {
            var fixture = new StealthPerceptionFixture();
            var perception = fixture.Perception;
            var facts = new List<AgentEvidence>();
            perception.Observed += facts.Add;
            fixture.World.BlindObserver = Civilian.InstanceId;
            fixture.World.PathGain = 0.8f;
            var candidate = fixture.Trace("heard", StimulusChannel.Hearing);

            perception.SenseTrace(Guard, candidate, 0);
            perception.SenseTrace(Civilian, candidate, 0);
            perception.PublishObservations();

            var strong = facts.Single(fact => fact.Observer.Value == Guard.InstanceId);
            var weak = facts.Single(fact => fact.Observer.Value == Civilian.InstanceId);
            Assert.That(strong.Confidence01, Is.EqualTo(0.4f).Within(1e-6));
            Assert.That(weak.Confidence01, Is.EqualTo(0.2f).Within(1e-6));
            Assert.That(weak.UncertaintyMeters, Is.GreaterThan(strong.UncertaintyMeters));
            Assert.That(Vector3.Distance(strong.Location.Position, fixture.World.Point.Position),
                Is.LessThanOrEqualTo(strong.UncertaintyMeters));
            Assert.That(strong.RecognizedSubject.IsValid, Is.False);
            Assert.That(fixture.World.LastPathTrace.Source.IsValid, Is.False);
            Assert.That(perception.TryReadSight(Guard, Target, 0, out _), Is.False);
        }

        [Test]
        public void MappedFlareNeedsQualifiedPathAndRefreshesWithoutRepublishingOrDisclosingCaster()
        {
            var fixture = new StealthPerceptionFixture();
            var perception = fixture.Perception;
            var facts = new List<AgentEvidence>();
            perception.Observed += facts.Add;
            fixture.World.Point = new AgentWorldPoint("mapped-region", Vector3.up * 20);
            fixture.World.TracePathReady = false;
            perception.SenseTrace(Guard, fixture.Trace("luminous-source", StimulusChannel.Sight), 0);

            fixture.World.TracePathReady = true;
            perception.SenseTrace(Guard, fixture.Trace("luminous-source", StimulusChannel.Sight, 1), 1);
            perception.PublishObservations();
            var original = facts.Single();
            Assert.That(original.Location.RegionId, Is.EqualTo("mapped-region"));
            Assert.That(original.Location.Position, Is.EqualTo(Vector3.up * 20));
            Assert.That(original.RecognizedSubject.IsValid, Is.False);
            Assert.That(original.Kind, Is.EqualTo(AgentEvidenceKind.IndirectClue));

            fixture.World.Point = new AgentWorldPoint("mapped-region", Vector3.up * 30);
            perception.SenseTrace(Guard, fixture.Trace("luminous-source", StimulusChannel.Sight, 2), 2);
            perception.PublishObservations();
            Assert.That(facts.Count, Is.EqualTo(1));
            Assert.That(perception.TryReadTraceEstimate(Guard, "luminous-source", 2, out var updated), Is.True);
            Assert.That(updated.ObservationId, Is.EqualTo(original.ObservationId));
            Assert.That(updated.Location.Position, Is.EqualTo(Vector3.up * 30));
            Assert.That(original.ObservedTick, Is.EqualTo(1));
        }

        [Test]
        public void PriorityFadesAndUsesAnOrdinalTieBreakAndSwitchMargin()
        {
            var observer = new AgentId(Guard.InstanceId);
            var point = new AgentWorldPoint("region", Vector3.zero);
            var A = new AgentEvidence("a", AgentEvidenceKind.IndirectClue, "sound", observer, default, point, 2,
                StimulusChannel.Hearing, 0.8f, 0, 10);
            var B = new AgentEvidence("b", AgentEvidenceKind.IndirectClue, "light", observer, default, point, 2,
                StimulusChannel.Sight, 0.8f, 0, 10);
            Assert.That(StealthTraceRules.CluePriority(A, 1, 5), Is.EqualTo(0.4f).Within(1e-6));
            Assert.That(StealthTraceRules.Outranks(A, 1, B, 1, 0, 5), Is.True);
            Assert.That(StealthTraceRules.Outranks(A, 1, B, 1, 0.1f, 5), Is.False);
            Assert.That(StealthTraceRules.Outranks(A, 1, B, 1, 0, 10), Is.False);
        }
    }
}
