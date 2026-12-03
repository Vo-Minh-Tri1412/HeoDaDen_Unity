using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Wanted;
using MochiGrove.TitanMission.Runtime.Betrayal;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.TitanMission.Tests.EditMode.Betrayal
{
    public sealed class TensionTrackerTests
    {
        private static readonly AgentId Titan = new("titan");
        private static readonly AgentWorldPoint Site = new("road", Vector3.one);
        private TensionDefinition definition;
        private TensionTracker tracker;

        [SetUp]
        public void SetUp()
        {
            definition = ScriptableObject.CreateInstance<TensionDefinition>();
            // TODO(author) Rank weights, thresholds and hypothetical chapter outcome IDs are fixtures.
            JsonUtility.FromJsonOverwrite(
                @"{""ranks"":[{""rankId"":""guard"",""warPressure"":2},{""rankId"":""captain"",""warPressure"":5}],
                  ""warPerDamage"":0.5,""overrunWar"":4,""confirmedLureWar"":9,""supportPerPublicGroup"":3,
                  ""witnessedInterceptionSupport"":5,
                  ""endings"":[{""outcomeId"":""TODO.example"",""maximumWar"":7,
                               ""minimumSupport"":3,""maximumSupport"":99,""maximumKnowledge"":2}]}", definition);
            tracker = Create();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(definition);

        [Test]
        public void RankedDeathsRealDamageOverrunAndK3AccumulateOnce()
        {
            var casualty = Death("guard-died");
            Assert.That(tracker.RecordSoldierDeath(casualty, "guard"), Is.True);
            Assert.That(tracker.RecordSoldierDeath(casualty, "guard"), Is.True);
            Assert.That(tracker.RecordSoldierDeath(casualty, "captain"), Is.False);
            Assert.That(tracker.RecordSoldierDeath(Death("captain-died"), "captain"), Is.True);
            Assert.That(tracker.RecordTitanDamage("blocked-hit", 0, 8), Is.False);
            Assert.That(tracker.RecordTitanDamage("building-taken-down", 6, 8), Is.True);
            Assert.That(tracker.RecordTitanDamage("building-taken-down", 6, 8), Is.True);
            Assert.That(tracker.RecordTitanOverrun("crossed-limit", 9), Is.True);
            Assert.That(tracker.RecordTitanOverrun("crossed-again", 10), Is.False);
            Assert.That(tracker.RecordKnowledge(SubjectKnowledgeLevel.K1, 10), Is.True);
            Assert.That(tracker.RecordKnowledge(SubjectKnowledgeLevel.K2, 11), Is.True);
            Assert.That(tracker.ReadForOutcome().WarPressure, Is.EqualTo(14));

            Assert.That(tracker.RecordKnowledge(SubjectKnowledgeLevel.K3, 12), Is.True);
            tracker = Restore(12);
            Assert.That(tracker.RecordKnowledge(SubjectKnowledgeLevel.K3, 13), Is.True);
            Assert.That(tracker.RecordKnowledge(SubjectKnowledgeLevel.K2, 13), Is.False);
            var summary = tracker.ReadForOutcome();
            Assert.That(summary.KnowledgeAt, Is.EqualTo(12));
            Assert.That(summary.SoldierDeathsByRank["guard"], Is.EqualTo(1));
            Assert.That(summary.SoldierDeathsByRank["captain"], Is.EqualTo(1));
            Assert.That(summary.TitanDamage, Is.EqualTo(6));
            Assert.That(summary.TitanOverran, Is.True);
            Assert.That(summary.WarPressure, Is.EqualTo(23));
            Assert.That(summary.PublicSupport, Is.Zero);
        }

        [Test]
        public void IndependentEyewitnessGroupsCountOnceAndOnlyTimelyPublicInterceptionAddsSupport()
        {
            Assert.That(tracker.RecordPublicSighting("first", 3, Sighting("different-target", 10, subject: new AgentId("not-titan"))), Is.False);
            Assert.That(tracker.RecordPublicSighting("first", 3, Sighting("heard", 10, direct: false)), Is.False);
            Assert.That(tracker.RecordPublicSighting("first", 3, Sighting("looked", 10)), Is.True);
            Assert.That(tracker.RecordPublicSighting("first", 3, Sighting("looked-again", 11)), Is.False);
            Assert.That(tracker.RecordPublicSighting("second", 7, Sighting("other-eyes", 12)), Is.True);
            Assert.That(tracker.RecordPublicInterception("intercept", "first", 20, 19, Sighting("late", 20)), Is.False);
            Assert.That(tracker.RecordPublicInterception("intercept", "missing-group", 19, 19, Sighting("unknown", 19)), Is.False);
            Assert.That(tracker.RecordPublicInterception("intercept", "first", 19, 19, Sighting("heard", 19, direct: false)), Is.False);
            Assert.That(tracker.RecordPublicInterception("intercept", "second", 19, 19, Sighting("saw-intercept", 19)), Is.True);

            tracker = Restore(19);
            Assert.That(tracker.RecordPublicInterception("intercept", "second", 19, 19, Sighting("saw-intercept", 19)), Is.True);
            var summary = tracker.ReadForOutcome();
            Assert.That(summary.PublicGroupsSeen, Is.EqualTo(2));
            Assert.That(summary.PublicPeopleSeen, Is.EqualTo(10));
            Assert.That(summary.PublicInterceptionAt, Is.EqualTo(19));
            Assert.That(summary.PublicInterceptionGroup, Is.EqualTo("second"));
            Assert.That(summary.PublicSupport, Is.EqualTo(11));
            Assert.That(summary.WarPressure, Is.Zero);
        }

        [Test]
        public void EndingSelectionReadsTheAuthoredPressureRangesAndKnowledgeBounds()
        {
            Assert.That(definition.SelectEnding(tracker.ReadForOutcome()), Is.Null);
            Assert.That(tracker.RecordPublicSighting("first", 3, Sighting("looked", 10)), Is.True);
            Assert.That(definition.SelectEnding(tracker.ReadForOutcome()), Is.EqualTo("TODO.example"));
            Assert.That(tracker.RecordKnowledge(SubjectKnowledgeLevel.K3, 12), Is.True);
            Assert.That(definition.SelectEnding(tracker.ReadForOutcome()), Is.Null);
        }

        private static CasualtyFact Death(string id) => new(id, new AgentId(id), "unit", "road", "body", Site, 7);

        private static AgentEvidence Sighting(string id, long tick, bool direct = true, AgentId? subject = null) => new(
            id, direct ? AgentEvidenceKind.ConfirmedSighting : AgentEvidenceKind.IndirectClue, "titan",
            new AgentId("eyewitness"), direct ? subject ?? Titan : default, Site, 0,
            direct ? StimulusChannel.Sight : StimulusChannel.Hearing, 1, tick, tick + 10);

        private TensionTracker Create() => new("attempt", Titan, definition);

        private TensionTracker Restore(long tick)
        {
            var restored = Create();
            restored.RestoreSection(JsonUtility.FromJson<TensionSaveSection>(JsonUtility.ToJson(tracker.CaptureSection())), tick);
            return restored;
        }
    }
}
