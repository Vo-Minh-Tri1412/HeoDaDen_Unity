using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Tests.EditMode.Information;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode
{
    public sealed class AppraisalEpisodeTests
    {
        private static readonly AgentId Observer = new("guard");
        private static readonly AgentId Actor = new("guest");
        private static readonly AgentId Recipient = new("relay");
        private static readonly AgentWorldPoint Point = new("region", Vector3.zero);
        private static readonly AppraisalContext Public = new("stranger", null, null, null, 12);
        private static readonly AppraisalContext Restricted = new("stranger", null, null, new[] { "restricted" }, 12);

        [TestCase(1)]
        [TestCase(4)]
        public void ObservedViolationAddsOneStepPerEpisodeAndEscalatesOnlyAtWarningDeadline(int cadence)
        {
            using var assets = new AppraisalTestAssets();
            var profile = assets.Profile("guard", new[]
            {
                AppraisalTestAssets.Rule(1, channels: StimulusChannel.Sight, relation: "stranger",
                    places: new[] { "restricted" })
            });
            var writer = new AgentAppraisal(new AgentSignalSource(), new EncounterMemory(),
                new AppraisalEpisodePolicy(6, (_, _) => 8));

            for (int tick = 0; tick < 8; tick += cadence)
                Assert.That(Evaluate(writer, profile, tick, Restricted).Attitude, Is.EqualTo(AgentAttitude.Attentive));

            Assert.That(Evaluate(writer, profile, 8, Restricted).Attitude, Is.EqualTo(AgentAttitude.Suspicious));
            Assert.That(Evaluate(writer, profile, 12, Public).Attitude, Is.EqualTo(AgentAttitude.Suspicious));
            Assert.That(Evaluate(writer, profile, 16, Public).Attitude, Is.EqualTo(AgentAttitude.Suspicious));
            writer.EndPerception(Observer, "track", 16);
            Assert.That(writer.TryGetAttention(Observer, Actor, 16, out _), Is.False);
            Assert.That(writer.TryReadDisposition(Observer, "track", 17, out var attitude), Is.True);
            Assert.That(attitude, Is.EqualTo(AgentAttitude.Suspicious));
            Assert.That(writer.TryReadDisposition(Observer, "track", 63, out _), Is.False);
        }

        [Test]
        public void LeavingRestrictedAreaBeforeDeadlinePreventsEscalation()
        {
            using var assets = new AppraisalTestAssets();
            var profile = assets.Profile("guard", new[]
            {
                AppraisalTestAssets.Rule(1, channels: StimulusChannel.Sight, places: new[] { "restricted" })
            });
            var writer = new AgentAppraisal(new AgentSignalSource(), new EncounterMemory(),
                new AppraisalEpisodePolicy(4, (_, _) => 5));

            Assert.That(Evaluate(writer, profile, 0, Public).Attitude, Is.EqualTo(AgentAttitude.Normal));
            Assert.That(Evaluate(writer, profile, 2, Restricted).Attitude, Is.EqualTo(AgentAttitude.Attentive));
            Assert.That(Evaluate(writer, profile, 6, Public).Attitude, Is.EqualTo(AgentAttitude.Attentive));
            Assert.That(Evaluate(writer, profile, 8, Public).Attitude, Is.EqualTo(AgentAttitude.Attentive));
        }

        [Test]
        public void HiddenHandDoesNotQualifyAndSimilarDescriptionsStayAnonymous()
        {
            using var assets = new AppraisalTestAssets();
            var cast = assets.Signal("cast", StimulusChannel.Sight);
            var profile = assets.Profile("guard", new[]
            {
                AppraisalTestAssets.Rule(1, cast, StimulusChannel.Sight, 0.5f, new[] { "hand" }),
                AppraisalTestAssets.Rule(1, channels: StimulusChannel.Sight, memories: new[] { "coat" })
            });
            var source = new AgentSignalSource();
            source.Register(cast);
            var memory = new EncounterMemory();
            Assert.That(memory.RecordFirsthand(new AgentEncounter("old", Observer, new AgentId("unknown-one"),
                Point, 0, 40, 1, new[] { "coat" })), Is.True);
            var writer = new AgentAppraisal(source, memory, new AppraisalEpisodePolicy(6));
            var headOnly = new PerceivedSignal(new AgentSignalValue("cast", 1, new[] { "head" }), StimulusChannel.Sight);
            var hand = new PerceivedSignal(new AgentSignalValue("cast", 1, new[] { "hand" }), StimulusChannel.Sight);

            Assert.That(Evaluate(writer, profile, 1, Public, new[] { headOnly }).Attitude, Is.EqualTo(AgentAttitude.Normal));
            Assert.That(Evaluate(writer, profile, 2, Public, new[] { headOnly }, new[] { "coat" }).Attitude,
                Is.EqualTo(AgentAttitude.Attentive));
            Assert.That(Evaluate(writer, profile, 3, Public, new[] { hand }, new[] { "coat" }).Attitude,
                Is.EqualTo(AgentAttitude.Suspicious));
            var second = new AgentPerceptionSample(Observer, default, Point, "another-track", 4, 30, 1,
                StimulusChannel.Sight, new[] { headOnly });
            Assert.That(writer.EvaluateAt(4, new AgentId("different-guest"), Point, second, Public, profile,
                null, new[] { "coat" }).Attitude, Is.EqualTo(AgentAttitude.Attentive));
            var remembered = new List<AgentEncounter>();
            memory.Collect(Observer, 4, remembered);
            Assert.That(remembered.Count, Is.EqualTo(1));
            Assert.That(remembered[0].RecognizedTarget, Is.EqualTo(new AgentId("unknown-one")));
        }

        [Test]
        public void OnlyFirsthandOrReceiptedCluesCanRaiseAlertAndNeverProjectAnActor()
        {
            using var assets = new AppraisalTestAssets();
            var profile = assets.Profile("guard", new[]
            {
                AppraisalTestAssets.Rule(2, channels: StimulusChannel.Hearing)
            });
            var memory = new EncounterMemory();
            var writer = new AgentAppraisal(new AgentSignalSource(), memory, new AppraisalEpisodePolicy(4));
            var clue = new AgentEvidence("sound", AgentEvidenceKind.IndirectClue, "fixture.noise", Observer,
                default, Point, 4, StimulusChannel.Hearing, 0.8f, 1, 20);
            Assert.That(writer.EvaluateClue(Observer, 1, clue, Public, profile, null).Attitude,
                Is.EqualTo(AgentAttitude.Normal));
            Assert.That(writer.AcceptObservation(clue), Is.True);
            Assert.That(writer.EvaluateClue(Observer, 1, clue, Public, profile, null).Attitude,
                Is.EqualTo(AgentAttitude.Suspicious));
            Assert.That(writer.EvaluateClue(Recipient, 1, clue, Public, profile, null).Attitude,
                Is.EqualTo(AgentAttitude.Normal));

            var channel = ScriptableObject.CreateInstance<ReportChannel>();
            try
            {
                JsonUtility.FromJsonOverwrite("{\"id\":\"voice\",\"rangeMeters\":4,\"delayTicks\":2,\"lifetimeTicks\":10}", channel);
                var world = new ReportChannelTestWorld();
                world.Positions[Observer] = 0;
                world.Positions[Recipient] = 1;
                var reports = new AgentReportDelivery(world, new[] { channel });
                var encounter = new AgentEncounter("remembered", Observer, default, Point, 1, 20, 0.8f, new[] { "coat" });
                var report = new AgentReport("report", Observer, clue, encounter, null, 1, 20);

                Assert.That(reports.TryQueue(new ReportDelivery("voice.1", report, "voice", Observer, Recipient, 1, null)),
                    Is.True);
                reports.Step(1);
                Assert.That(writer.AcceptClueReceipt(reports, "report", Recipient), Is.False);
                reports.Step(3);
                Assert.That(writer.AcceptClueReceipt(reports, "report", Recipient), Is.True);
                Assert.That(writer.EvaluateClue(Recipient, 2, clue, Public, profile, null).Attitude,
                    Is.EqualTo(AgentAttitude.Normal));
                Assert.That(writer.EvaluateClue(Recipient, 3, clue, Public, profile, null).Attitude,
                    Is.EqualTo(AgentAttitude.Suspicious));
                Assert.That(writer.TryGetAttention(Recipient, Actor, 3, out _), Is.False);

                var readBack = new EncounterMemory();
                var restored = new AgentAppraisal(new AgentSignalSource(), readBack, new AppraisalEpisodePolicy(4));
                restored.RegisterProfile(profile);
                Assert.That(restored.TryRestoreStealth(writer.CaptureStealthSnapshot(3)), Is.True);
                Assert.That(restored.EvaluateClue(Recipient, 3, clue, Public, profile, null).Attitude,
                    Is.EqualTo(AgentAttitude.Suspicious));
                Assert.That(restored.AcceptClueReceipt(reports, "report", Recipient), Is.False);
                var retained = new List<AgentEncounter>();
                readBack.Collect(Recipient, 4, retained);
                Assert.That(retained.Count, Is.EqualTo(1));
                Assert.That(retained[0].Observer, Is.EqualTo(Observer));
                Assert.That(retained[0].ObservedTick, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(channel);
            }
        }

        private static AppraisalDecision Evaluate(AgentAppraisal writer, AppraisalProfile profile, long tick,
            in AppraisalContext context, IReadOnlyList<PerceivedSignal> signals = null, IReadOnlyList<string> tags = null) =>
            writer.EvaluateAt(tick, Actor, Point, new AgentPerceptionSample(Observer, default, Point,
                "track", tick, 56, 1, StimulusChannel.Sight, signals), context, profile, null, tags);
    }
}
