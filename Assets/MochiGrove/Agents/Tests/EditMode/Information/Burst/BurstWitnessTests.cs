using System.Collections.Generic;
using System.Reflection;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Information.Burst;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Information.Burst
{
    public sealed class BurstWitnessTests
    {
        private const string Kind = "fixture-flare";
        private static readonly SubjectRef Hill = new(SubjectKind.Agent, "hillside", 1);
        private static readonly SubjectRef Roof = new(SubjectKind.Agent, "roof", 1);
        private static readonly SubjectRef Missing = new(SubjectKind.Agent, "unverified-proxy", 1);

        [Test]
        public void OneRisingTraceKeepsIdentityAfterCheckpointAndOnlyQualifiedObserversLearnIt()
        {
            var definition = ScriptableObject.CreateInstance<AgentTraceDefinition>();
            try
            {
                Set(definition, "id", Kind);
                Set(definition, "channels", StimulusChannel.Sight);
                Set(definition, "queryLane", TraceQueryLane.LongRange);
                Set(definition, "lifetimeTicks", 360);
                var map = new BurstWitnessWorld();
                var field = new AgentTraceField(new[] { definition }, map);
                var adapter = new BurstFlareTrace(field, definition);
                var first = new AgentWorldPoint("bank", Vector3.zero);
                var high = new AgentWorldPoint("bank", Vector3.up * 20);
                Assert.That(adapter.TryProject("light-1", first, 0, 0, 360, 350, 1, 0), Is.True);
                Assert.That(adapter.TryProject("light-2", high, 0, 0, 360, 350, 1, 0), Is.True);
                var hill = new AgentWorldPoint("hill", Vector3.zero);
                field.Publish(new AgentTrace("footstep", "local", hill, new AgentId("walker"), 0, 0,
                    10, StimulusChannel.Sight, 1, 10, 0));
                var candidates = new List<AgentTraceCandidate>();
                var limited = new AgentTraceQuery(hill, 350, StimulusChannel.Sight, 0, 1);
                field.CollectCandidates(limited, TraceQueryLane.Local, candidates);
                field.CollectCandidates(limited, TraceQueryLane.LongRange, candidates);
                Assert.That(candidates.ConvertAll(candidate => candidate.Trace.TraceId),
                    Is.EqualTo(new[] { "footstep", "light-1" }));
                Assert.That(candidates[1].Trace.Location.RegionId, Is.EqualTo("hill"));
                Assert.That(candidates[1].DistanceMeters, Is.EqualTo(60));
                Assert.That(candidates[1].EffectiveRangeMeters, Is.EqualTo(350));
                Assert.That(candidates[0].Trace.Source.IsValid, Is.False);
                candidates.Clear();
                field.CollectCandidates(new AgentTraceQuery(new AgentWorldPoint("unmapped", Vector3.zero), 350,
                    StimulusChannel.Sight, 0, 2), TraceQueryLane.LongRange, candidates);
                Assert.That(candidates, Is.Empty);
                var perception = MakePerception();
                var observed = new List<AgentEvidence>();
                perception.Observed += observed.Add;
                Sense(perception, field, Hill, 0);
                perception.PublishObservations();
                Assert.That(observed.Count, Is.EqualTo(1));
                Assert.That(adapter.TryProject("light-1", high, 0, 41, 360, 350, 1, 0), Is.True);
                Sense(perception, field, Hill, 41);
                Sense(perception, field, Roof, 41);
                Sense(perception, field, Missing, 41);
                perception.PublishObservations();
                Assert.That(observed.Count, Is.EqualTo(2));
                Assert.That(observed[1].Observer.Value, Is.EqualTo("hillside"));
                Assert.That(observed[1].Kind, Is.EqualTo(AgentEvidenceKind.IndirectClue));
                Assert.That(observed[1].RecognizedSubject.IsValid, Is.False);
                Assert.That(observed[1].UncertaintyMeters, Is.EqualTo(8));
                Assert.That(observed[1].ObservedTick, Is.EqualTo(41));

                var restoredField = AgentTraceField.Restore(field.CaptureSnapshot(), new[] { definition }, map);
                var restored = MakePerception();
                Assert.That(restored.TryRestore(perception.CaptureSnapshot()), Is.True);
                restored.Observed += observed.Add;
                var projection = new BurstFlareTrace(restoredField, definition);
                Assert.That(projection.TryProject("light-1", high, 0, 42, 360, 350, 1, 0), Is.True);
                Sense(restored, restoredField, Hill, 42);
                restored.PublishObservations();
                Assert.That(observed.Count, Is.EqualTo(2));
                Assert.That(projection.TryProject("light-1", high, 0, 360, 360, 350, 1, 0), Is.False);
            }
            finally { Object.DestroyImmediate(definition); }
        }

        [Test]
        public void OnlyOriginalObserverCanAppraiseTheFlareUntilInformationDeliversAReceipt()
        {
            using var assets = new AppraisalTestAssets();
            var signals = new AgentSignalSource();
            var definition = assets.Signal(Kind, StimulusChannel.Sight);
            signals.Register(definition);
            var appraisal = new AgentAppraisal(signals, new EncounterMemory(), new AppraisalEpisodePolicy(120));
            var evidence = new AgentEvidence("witness-1", AgentEvidenceKind.IndirectClue, Kind,
                new AgentId("scout"), default, new AgentWorldPoint("bank", Vector3.zero),
                8, StimulusChannel.Sight, 0.8f, 10, 100);
            var rules = new[] { AppraisalTestAssets.Rule(2, definition, StimulusChannel.Sight, 0.5f) };
            var scout = assets.Profile("scout", rules, new[]
            {
                AppraisalTestAssets.Response("inspect-glow", 1, "investigate", AgentAttitude.Suspicious)
            }, new[] { "investigate" });
            var guard = assets.Profile("guard", rules, new[]
            {
                AppraisalTestAssets.Response("hold-post", 1, "guard", AgentAttitude.Suspicious)
            }, new[] { "guard" });

            Assert.That(appraisal.AcceptObservation(evidence), Is.True);
            Assert.That(appraisal.AcceptObservation(evidence), Is.False);
            Assert.That(appraisal.EvaluateClue(evidence.Observer, 11, evidence, default, scout, null).IntentId,
                Is.EqualTo("inspect-glow"));
            var recipient = new AgentId("guard");
            Assert.That(appraisal.EvaluateClue(recipient, 11, evidence, default, guard, null).IntentId, Is.Null);
            var channel = ScriptableObject.CreateInstance<ReportChannel>();
            try
            {
                JsonUtility.FromJsonOverwrite("{\"id\":\"handoff\",\"rangeMeters\":2,\"delayTicks\":0,\"lifetimeTicks\":20}", channel);
                var world = new ReportChannelTestWorld();
                world.Positions.Add(evidence.Observer, 0);
                world.Positions.Add(recipient, 1);
                var delivery = new AgentReportDelivery(world, new[] { channel });
                var report = new AgentReport("glow-report", evidence.Observer, evidence, null, null, 11, 99);
                var handoff = new ReportDelivery("glow-handoff", report, "handoff", evidence.Observer, recipient, 11, null);
                Assert.That(delivery.TryQueue(handoff), Is.True);
                delivery.Step(11);
                Assert.That(appraisal.AcceptClueReceipt(delivery, report.ReportId, new AgentId("stranger")), Is.False);
                Assert.That(appraisal.AcceptClueReceipt(delivery, report.ReportId, recipient), Is.True);
                Assert.That(appraisal.AcceptClueReceipt(delivery, report.ReportId, recipient), Is.False);
                Assert.That(appraisal.EvaluateClue(recipient, 11, evidence, default, guard, null).IntentId,
                    Is.EqualTo("hold-post"));
            }
            finally { Object.DestroyImmediate(channel); }
            Assert.That(appraisal.EvaluateClue(evidence.Observer, 100, evidence, default, scout, null).IntentId,
                Is.Null);
        }

        private static AgentPerception MakePerception()
        {
            // TODO(author): sensing values for a test layout.
            var senses = new AgentSenses
            {
                sightRange = 30, fieldOfView = 80, identificationSeconds = 0.2f,
                hearingThreshold = 0.2f, scentThreshold = 0.2f
            };
            var profile = new PerceptionProfile(senses, 70, new SightBand(16, 150, 100, 0.3f),
                1, 0.35f, 0.25f, 0.10f, 0.65f, 0.45f, 12, 12, 60, 0.10f, 2, 8);
            return new AgentPerception(new BurstWitnessWorld(), subject => new AgentId(subject.InstanceId),
                _ => profile, (_, _) => AgentDetail.Near, (_, _) => default);
        }

        private static void Sense(AgentPerception perception, IAgentTraceField field, SubjectRef observer, long tick)
        {
            var candidates = new List<AgentTraceCandidate>();
            field.CollectCandidates(new AgentTraceQuery(new AgentWorldPoint("hill", Vector3.zero), 350,
                StimulusChannel.Sight, tick, 4), TraceQueryLane.LongRange, candidates);
            foreach (var candidate in candidates)
                perception.SenseTrace(observer, candidate, tick);
        }

        private static void Set(AgentTraceDefinition asset, string field, object value) =>
            typeof(AgentTraceDefinition).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(asset, value);
    }
}
