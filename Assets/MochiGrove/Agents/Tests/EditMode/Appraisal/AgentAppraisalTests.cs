using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode
{
    public sealed class AgentAppraisalTests
    {
        private static readonly AgentId Guard = new("guard");
        private static readonly AgentId Civilian = new("civilian");
        private static readonly AgentId Traveller = new("traveller");
        private static readonly AgentWorldPoint ObserverPosition = new("area", new Vector3(1, 2, 3));
        private static readonly AgentWorldPoint TargetPosition = new("area", Vector3.zero);
        private AppraisalTestAssets assets;
        private AgentSignalSource signals;
        private EncounterMemory memory;
        private AgentAppraisal appraisal;
        private IAgentAppraisal contract;

        [SetUp]
        public void SetUp()
        {
            assets = new AppraisalTestAssets();
            signals = new AgentSignalSource();
            memory = new EncounterMemory();
            appraisal = new AgentAppraisal(signals, memory);
            contract = appraisal;
        }

        [TearDown]
        public void TearDown() => assets.Dispose();

        [Test]
        public void InterruptedSightResetsRecognitionAndLeavesOneAttributedMemory()
        {
            Assert.That(appraisal.ObserveKnownTarget(Guard, Traveller, TargetPosition, 1, 3, 10), Is.False);
            appraisal.EndKnownTargetSight(Guard);
            Assert.That(appraisal.ObserveKnownTarget(Guard, Traveller, TargetPosition, 4, 3, 10), Is.False);
            Assert.That(appraisal.ObserveKnownTarget(Guard, Traveller, TargetPosition, 7, 3, 10), Is.True);
            Assert.That(appraisal.ObserveKnownTarget(Guard, Traveller, TargetPosition, 8, 3, 10), Is.True);

            var known = new List<AgentEncounter>();
            memory.Collect(Guard, 8, known);
            Assert.That(known, Has.Count.EqualTo(1));
            Assert.That(known[0].RecognizedTarget, Is.EqualTo(Traveller));
            Assert.That(known[0].ObservedTick, Is.EqualTo(7));
        }

        [TestCase(StimulusChannel.Sight, StimulusChannel.Sight, "heat", "gesture", .8f, AgentAttitude.Alarmed)]
        [TestCase(StimulusChannel.Hearing, StimulusChannel.Sight, "heat", "gesture", .8f, AgentAttitude.Normal)]
        [TestCase(StimulusChannel.Sight, StimulusChannel.Hearing, "heat", "gesture", .8f, AgentAttitude.Normal)]
        [TestCase(StimulusChannel.Sight | StimulusChannel.Hearing, StimulusChannel.Hearing, "heat", "gesture", .8f,
            AgentAttitude.Normal)]
        [TestCase(StimulusChannel.Sight, StimulusChannel.Sight, "cold", "gesture", .8f, AgentAttitude.Normal)]
        [TestCase(StimulusChannel.Sight, StimulusChannel.Sight, "heat", "trace", .8f, AgentAttitude.Normal)]
        [TestCase(StimulusChannel.Sight, StimulusChannel.Sight, "heat", "gesture", .79f, AgentAttitude.Normal)]
        public void CastingRequiresASensedSignalWithEnoughStrengthAndBothQualifiers(StimulusChannel usable,
            StimulusChannel readingChannel, string element, string method, float strength, AgentAttitude expected)
        {
            var cast = assets.Signal("cast", StimulusChannel.Sight | StimulusChannel.Hearing);
            signals.Register(cast);
            var profile = assets.Profile("guard", new[]
            {
                AppraisalTestAssets.Rule(3, cast, StimulusChannel.Sight, .8f, new[] { "heat", "gesture" })
            });
            var seen = new PerceivedSignal(new AgentSignalValue("cast", strength, new[] { element, method }), readingChannel);
            var sample = Sample(Guard, "local-1", 1, channels: usable, values: new[] { seen });

            Assert.That(contract.Evaluate(Traveller, ObserverPosition, sample, default, profile, null).Attitude,
                Is.EqualTo(expected));
        }

        [Test]
        public void AuthoritativeEmissionAndWrongDefinitionChannelCannotStandInForPerception()
        {
            var cast = assets.Signal("cast", StimulusChannel.Sight);
            signals.Register(cast);
            var emission = new AgentSignalValue("cast", 1, null);
            Assert.That(signals.TryPublish(new AgentSignalFrame(Traveller, TargetPosition, 1, new[] { emission })), Is.True);
            var profile = assets.Profile("guard", new[] { AppraisalTestAssets.Rule(3, cast) });

            var unseen = Sample(Guard, "local-1", 1);
            var misrouted = Sample(Guard, "local-1", 2, channels: StimulusChannel.Hearing,
                values: new[] { new PerceivedSignal(emission, StimulusChannel.Hearing) });
            Assert.That(contract.Evaluate(Traveller, ObserverPosition, unseen, default, profile, null).Attitude,
                Is.EqualTo(AgentAttitude.Normal));
            Assert.That(contract.Evaluate(Traveller, ObserverPosition, misrouted, default, profile, null).Attitude,
                Is.EqualTo(AgentAttitude.Normal));
        }

        [TestCase(21.99f, "stranger", "cautious", "witnessed", "gate", AgentAttitude.Normal)]
        [TestCase(22f, "stranger", "cautious", "witnessed", "gate", AgentAttitude.Suspicious)]
        [TestCase(0f, "stranger", "cautious", "witnessed", "gate", AgentAttitude.Suspicious)]
        [TestCase(4f, "stranger", "cautious", "witnessed", "gate", AgentAttitude.Normal)]
        [TestCase(23f, "ally", "cautious", "witnessed", "gate", AgentAttitude.Normal)]
        [TestCase(23f, "stranger", "calm", "witnessed", "gate", AgentAttitude.Normal)]
        [TestCase(23f, "stranger", "cautious", "unknown", "gate", AgentAttitude.Normal)]
        [TestCase(23f, "stranger", "cautious", "witnessed", "field", AgentAttitude.Normal)]
        public void ContextOnlyRuleUsesRelationshipTemperamentMemoryPlaceAndHalfOpenNightHours(float hour,
            string relation, string temperament, string memoryTag, string place, AgentAttitude expected)
        {
            var profile = assets.Profile("guard", new[]
            {
                AppraisalTestAssets.Rule(2, relation: "stranger", temperament: "cautious",
                    memories: new[] { "witnessed" }, places: new[] { "gate" }, startHour: 22, endHour: 4, restrictHours: true)
            });
            var context = new AppraisalContext(relation, temperament, new[] { memoryTag }, new[] { place }, hour);

            var result = contract.Evaluate(Traveller, ObserverPosition, Sample(Guard, "local-1", 1), context, profile, null);

            Assert.That(result.Attitude, Is.EqualTo(expected));
        }

        [Test]
        public void ContinuousTrackUsesAllFiveAttitudesAndAppliesEachSampleOnce()
        {
            var profile = assets.Profile("guard", new[] { AppraisalTestAssets.Rule(1, relation: "stranger") });
            var context = new AppraisalContext("stranger", null, null, null, 12);
            var baseline = Sample(Guard, "local-1", 1, lifetime: 3);
            Assert.That(contract.Evaluate(Traveller, ObserverPosition, baseline, default, profile, null).Attitude,
                Is.EqualTo(AgentAttitude.Normal));

            for (int tick = 2; tick <= 6; tick++)
            {
                var sample = Sample(Guard, "local-1", tick, lifetime: 3);
                var expected = (AgentAttitude)Math.Min(tick - 1, (int)AgentAttitude.Hostile);
                Assert.That(contract.Evaluate(Traveller, ObserverPosition, sample, context, profile, null).Attitude,
                    Is.EqualTo(expected));
                Assert.That(contract.Evaluate(Traveller, ObserverPosition, sample, context, profile, null).Attitude,
                    Is.EqualTo(expected));
            }
        }

        [Test]
        public void RulesApplyHigherPriorityFirstAndUseAuthoredOrderForEqualPriority()
        {
            var profile = assets.Profile("guard", new[]
            {
                AppraisalTestAssets.Rule(int.MinValue),
                AppraisalTestAssets.Rule(int.MaxValue, priority: 10),
                AppraisalTestAssets.Rule(2)
            });

            var decision = contract.Evaluate(Traveller, ObserverPosition, Sample(Guard, "local-1", 1), default, profile, null);

            Assert.That(decision.Attitude, Is.EqualTo(AgentAttitude.Suspicious));
        }

        [Test]
        public void ArchetypeProfilesChooseQuestionGreetingAndAlarmFromLocalBehaviour()
        {
            var cast = assets.Signal("cast", StimulusChannel.Sight);
            signals.Register(cast);
            var guard = assets.Profile("guard", new[] { AppraisalTestAssets.Rule(3, cast) },
                new[]
                {
                    AppraisalTestAssets.Response("question", 1, maximum: AgentAttitude.Attentive, dialogue: "question-hook"),
                    AppraisalTestAssets.Response("raise-alarm", 1, minimum: AgentAttitude.Alarmed)
                });
            var civilian = assets.Profile("civilian", responses: new[]
            {
                AppraisalTestAssets.Response("greet", 1, dialogue: "greet-hook"),
                AppraisalTestAssets.Response("trade", .8f, "trade")
            }, capabilities: new[] { "trade" }, margin: .25f);
            appraisal.RegisterProfile(guard);
            appraisal.RegisterProfile(civilian);
            Assert.That(appraisal.TryGetProfile("guard", out var bound), Is.True);
            Assert.That(bound, Is.SameAs(guard));

            var quietGuard = contract.Evaluate(Traveller, ObserverPosition, Sample(Guard, "local-1", 1), default, bound, null);
            var quietCivilian = contract.Evaluate(Traveller, ObserverPosition, Sample(Civilian, "local-1", 1),
                default, civilian, null);
            var trade = contract.Evaluate(Traveller, ObserverPosition, Sample(Civilian, "local-1", 2),
                default, civilian, "trade");
            var seenCast = new PerceivedSignal(new AgentSignalValue("cast", 1, null), StimulusChannel.Sight);
            var alarmingGuard = contract.Evaluate(Traveller, ObserverPosition,
                Sample(Guard, "local-1", 2, values: new[] { seenCast }), default, guard, "question");

            Assert.That(quietGuard.IntentId, Is.EqualTo("question"));
            Assert.That(quietGuard.DialogueHookId, Is.EqualTo("question-hook"));
            Assert.That(quietCivilian.IntentId, Is.EqualTo("greet"));
            Assert.That(trade.IntentId, Is.EqualTo("trade"));
            Assert.That(alarmingGuard.IntentId, Is.EqualTo("raise-alarm"));
            Assert.That(alarmingGuard.Attitude, Is.EqualTo(AgentAttitude.Alarmed));
        }

        [Test]
        public void UtilityUsesOrdinalTiesLegalCapabilitiesAndCommitmentMargin()
        {
            var profile = assets.Profile("guard", responses: new[]
            {
                AppraisalTestAssets.Response("b", .75f),
                AppraisalTestAssets.Response("illegal", 1, "missing"),
                AppraisalTestAssets.Response("c", .5f),
                AppraisalTestAssets.Response("a", .75f, dialogue: "a-hook")
            }, margin: .25f);

            var tied = contract.Evaluate(Traveller, ObserverPosition, Sample(Guard, "local-1", 1), default, profile, "illegal");
            var committed = contract.Evaluate(Traveller, ObserverPosition, Sample(Guard, "local-1", 2), default, profile, "c");

            Assert.That(tied.IntentId, Is.EqualTo("a"));
            Assert.That(tied.DialogueHookId, Is.EqualTo("a-hook"));
            Assert.That(committed.IntentId, Is.EqualTo("c"));
        }

        [Test]
        public void HudAppendsOnlyCurrentObserversAndDropsExpiredAndMissedTracks()
        {
            var profile = assets.Profile("guard", new[] { AppraisalTestAssets.Rule(1) });
            var guard = Sample(Guard, "local-1", 10, lifetime: 3);
            var civilian = Sample(Civilian, "local-1", 10, lifetime: 5);
            contract.Evaluate(Traveller, ObserverPosition, guard, default, profile, null);
            contract.Evaluate(Traveller, ObserverPosition, civilian, default, profile, null);

            var destination = new List<AgentAttention> { default };
            contract.CollectObservers(Traveller, 11, destination);
            Assert.That(destination.ConvertAll(item => item.Observer), Is.EqualTo(new[] { default(AgentId), Civilian, Guard }));
            Assert.That(destination[2].ObservedActor, Is.EqualTo(Traveller));
            Assert.That(destination[2].ObserverPosition.Position, Is.EqualTo(ObserverPosition.Position));
            Assert.That(destination[2].Detection01, Is.EqualTo(.5f));
            Assert.That(contract.TryGetAttention(Traveller, Guard, 11, out _), Is.False);
            Assert.That(contract.TryGetAttention(Guard, Traveller, 12, out _), Is.True);
            Assert.That(contract.TryGetAttention(Guard, Traveller, 13, out _), Is.False);

            contract.EndPerception(Civilian, "local-1", 13);
            destination.Clear();
            contract.CollectObservers(Traveller, 13, destination);
            Assert.That(destination, Is.Empty);
            Assert.That(appraisal.EvaluateAt(13, Traveller, ObserverPosition, guard, default, profile, null).Attitude,
                Is.EqualTo(AgentAttitude.Normal));
            Assert.That(contract.Evaluate(Traveller, ObserverPosition, civilian, default, profile, null).Attitude,
                Is.EqualTo(AgentAttitude.Normal));
            appraisal.DiscardBefore(14);

            var renewed = contract.Evaluate(Traveller, ObserverPosition, Sample(Civilian, "local-1", 14), default, profile, null);
            Assert.That(renewed.Attitude, Is.EqualTo(AgentAttitude.Attentive));
        }

        [Test]
        public void TrackReplacementAndLossNeverReviveAnOlderHudCue()
        {
            var profile = assets.Profile("guard", new[] { AppraisalTestAssets.Rule(1) });
            contract.Evaluate(Traveller, ObserverPosition, Sample(Guard, "old", 10, lifetime: 20), default, profile, null);
            contract.Evaluate(Traveller, ObserverPosition, Sample(Guard, "old", 11, lifetime: 20), default, profile, null);
            var newTrack = contract.Evaluate(Traveller, ObserverPosition, Sample(Guard, "new", 12), default, profile, null);
            Assert.That(newTrack.Attitude, Is.EqualTo(AgentAttitude.Attentive));
            Assert.That(contract.TryGetAttention(Guard, Traveller, 12, out var active), Is.True);
            Assert.That(active.SampleTick, Is.EqualTo(12));

            var miss = Sample(Guard, "new", 13, channels: StimulusChannel.None);
            contract.Evaluate(Traveller, ObserverPosition, miss, default, profile, null);
            Assert.That(contract.TryGetAttention(Guard, Traveller, 13, out _), Is.False);

            contract.EndPerception(Guard, "new", 15);
            var delayed = Sample(Guard, "new", 14);
            Assert.That(appraisal.EvaluateAt(15, Traveller, ObserverPosition, delayed, default, profile, null).Attitude,
                Is.EqualTo(AgentAttitude.Normal));
            Assert.That(contract.TryGetAttention(Guard, Traveller, 15, out _), Is.False);
        }

        [Test]
        public void TwoUnfamiliarEncountersRecallPerceivedDescriptionWithoutRememberingTheAuthoritativeActor()
        {
            var description = new[] { "coat-mark", "pack-shape" };
            var profile = assets.Profile("guard", new[] { AppraisalTestAssets.Rule(2, memories: description) });
            var first = Sample(Guard, "first", 5);
            Assert.That(appraisal.EvaluateAt(5, Traveller, ObserverPosition, first, default, profile, null, description).Attitude,
                Is.EqualTo(AgentAttitude.Normal));
            Assert.That(memory.RecordFirsthand(new AgentEncounter("seen-1", Guard, first.RecognizedTarget,
                TargetPosition, 5, 30, .7f, description)), Is.True);
            contract.EndPerception(Guard, "first", 6);

            var sameDescription = new AgentId("another-traveller");
            var second = Sample(Guard, "second", 7);
            Assert.That(appraisal.EvaluateAt(7, sameDescription, ObserverPosition, second, default, profile, null,
                new[] { "pack-shape", "coat-mark", "mud" }).Attitude, Is.EqualTo(AgentAttitude.Suspicious));
            var partial = Sample(Guard, "partial", 8);
            Assert.That(appraisal.EvaluateAt(8, Traveller, ObserverPosition, partial, default, profile, null,
                new[] { "coat-mark" }).Attitude, Is.EqualTo(AgentAttitude.Normal));
            var unrelatedObserver = Sample(Civilian, "second", 7);
            Assert.That(appraisal.EvaluateAt(7, sameDescription, ObserverPosition, unrelatedObserver, default, profile,
                null, description).Attitude, Is.EqualTo(AgentAttitude.Normal));
        }

        [Test]
        public void IdentityBasedRecallRequiresIdentityInTheNewSample()
        {
            Assert.That(memory.RecordFirsthand(new AgentEncounter("seen-1", Guard, Traveller, TargetPosition,
                1, 30, 1, new[] { "trusted" })), Is.True);
            var profile = assets.Profile("guard", new[] { AppraisalTestAssets.Rule(1, memories: new[] { "trusted" }) });
            var unknown = Sample(Guard, "unknown", 2);
            var heard = Sample(Guard, "heard", 3, channels: StimulusChannel.Hearing, recognized: Traveller);
            var recognized = Sample(Guard, "recognized", 4, recognized: Traveller);

            Assert.That(contract.Evaluate(Traveller, ObserverPosition, unknown, default, profile, null).Attitude,
                Is.EqualTo(AgentAttitude.Normal));
            Assert.That(contract.Evaluate(Traveller, ObserverPosition, heard, default, profile, null).Attitude,
                Is.EqualTo(AgentAttitude.Normal));
            Assert.That(contract.Evaluate(Traveller, ObserverPosition, recognized, default, profile, null).Attitude,
                Is.EqualTo(AgentAttitude.Attentive));
        }

        private static AgentPerceptionSample Sample(AgentId observer, string track, long tick, long lifetime = 5,
            StimulusChannel channels = StimulusChannel.Sight, IReadOnlyList<PerceivedSignal> values = null,
            AgentId recognized = default) =>
            new(observer, recognized, TargetPosition, track, tick, tick + lifetime, .5f, channels, values);
    }
}
