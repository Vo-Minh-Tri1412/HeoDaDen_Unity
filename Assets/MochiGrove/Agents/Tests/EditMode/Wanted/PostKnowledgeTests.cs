using System;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Wanted;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Wanted
{
    public sealed class PostKnowledgeTests
    {
        private const string North = "north";
        private const string South = "south";
        private static readonly AgentId NorthCommander = new("north-commander");
        private static readonly AgentId SouthCommander = new("south-commander");
        private static readonly AgentId Subject = new("traveller");
        private static readonly AgentId First = new("first-witness");
        private static readonly AgentId Second = new("second-witness");
        private static readonly AgentWorldPoint Point = new("valley", Vector3.zero);

        [TestCase(PostAlertLevel.C0, false)]
        [TestCase(PostAlertLevel.C1, false)]
        [TestCase(PostAlertLevel.C2, true)]
        [TestCase(PostAlertLevel.C3, true)]
        public void SingleUntrustedClueStaysFadedEvenWhenAlertAllowsResponse(PostAlertLevel alert, bool acts)
        {
            var knowledge = new PostKnowledge(Posts());
            Assert.That(knowledge.Read(North, Subject).CanActOnTitanReport(alert), Is.False);
            Receive(knowledge, North, First, "first", PostIntelKind.TitanClue, "tracks");

            var read = knowledge.Read(North, Subject);
            Assert.That(read.Titan.Certainty, Is.EqualTo(WantedCertainty.Faded));
            Assert.That(read.Titan.Source.Value.SourceId, Is.EqualTo("delivery-first"));
            Assert.That(read.CanActOnTitanReport(alert), Is.EqualTo(acts));
            Assert.That(knowledge.Read(South, Subject).Titan.Certainty, Is.EqualTo(WantedCertainty.Hidden));
            Assert.That(knowledge.Read(North, new AgentId("another-traveller")).Titan.Certainty,
                Is.EqualTo(WantedCertainty.Hidden));
        }

        [Test]
        public void OneTrustedClueAllowsResponseAtC0WithoutChangingCertainty()
        {
            var knowledge = new PostKnowledge(Posts());
            Receive(knowledge, North, First, "tracks", PostIntelKind.TitanClue, trusted: true);

            var read = knowledge.Read(North, Subject);
            Assert.That(read.Titan.Certainty, Is.EqualTo(WantedCertainty.Faded));
            Assert.That(read.CanActOnTitanReport(PostAlertLevel.C0), Is.True);
        }

        [Test]
        public void MatchingReportsMustReachSamePostFromIndependentObservers()
        {
            var knowledge = new PostKnowledge(Posts());
            Receive(knowledge, North, First, "first", PostIntelKind.TitanClue, "tracks");
            var relay = Receipt(NorthCommander, First, "first", PostIntelKind.TitanClue, "different-courier");
            Assert.That(knowledge.AcceptReceipt(North, Subject, relay, PostIntelKind.TitanClue, "tracks"), Is.False);
            Receive(knowledge, North, First, "repeated", PostIntelKind.TitanClue, "tracks");
            Receive(knowledge, North, Second, "other-claim", PostIntelKind.TitanClue, "different-place");
            Receive(knowledge, South, Second, "south", PostIntelKind.TitanClue, "tracks");
            Assert.That(knowledge.Read(North, Subject).Titan.Certainty, Is.EqualTo(WantedCertainty.Faded));

            Receive(knowledge, North, Second, "second", PostIntelKind.TitanClue, "tracks");

            var read = knowledge.Read(North, Subject);
            Assert.That(read.Titan.Certainty, Is.EqualTo(WantedCertainty.Solid));
            Assert.That(read.Titan.Source.Value.OriginalObserver,
                Is.Not.EqualTo(read.Titan.Corroboration.Value.OriginalObserver));
            Assert.That(read.CanActOnTitanReport(PostAlertLevel.C0), Is.True);
            Assert.That(knowledge.Read(South, Subject).Titan.Certainty, Is.EqualTo(WantedCertainty.Faded));
        }

        [Test]
        public void OnlyConfirmedSightingsDeliveredOrSecuredCanShowSolidAlone()
        {
            var knowledge = new PostKnowledge(Posts());
            var clue = Receipt(NorthCommander, First, "clue", PostIntelKind.TitanClue);
            var sighting = Receipt(NorthCommander, First, "sighting", PostIntelKind.TitanSighting);
            Assert.That(knowledge.AcceptReceipt(North, Subject, clue, PostIntelKind.TitanSighting), Is.False);
            Assert.That(knowledge.AcceptReceipt(South, Subject, sighting, PostIntelKind.TitanSighting), Is.False);
            Assert.That(knowledge.AcceptReceipt(North, Subject,
                new ReportReceipt(sighting.Delivery, 1), PostIntelKind.TitanSighting), Is.False);
            Assert.That(knowledge.AcceptReceipt(North, Subject, sighting, PostIntelKind.TitanSighting), Is.True);
            Assert.That(knowledge.Read(North, Subject).Titan.Source.Value.SourceId, Is.EqualTo("delivery-sighting"));

            var escape = new SecureEscapeFact("secured", sighting.Delivery.Report.Evidence.Value, South, 6);
            Assert.That(knowledge.RecordSecuredSighting(Subject, escape), Is.True);
            Assert.That(knowledge.Read(South, Subject).Titan.Certainty, Is.EqualTo(WantedCertainty.Solid));
            Assert.That(knowledge.Read(South, Subject).Titan.Source.Value.SourceId, Is.EqualTo("secured"));
        }

        [TestCase(PostIntelKind.L3)]
        [TestCase(PostIntelKind.L4)]
        [TestCase(PostIntelKind.L5)]
        public void WeakLeadsStartFadedAndNeedIndependentMatchingToShowDescription(PostIntelKind kind)
        {
            var knowledge = new PostKnowledge(Posts());
            var unknown = knowledge.Read(North, Subject);
            Assert.That(unknown.K, Is.EqualTo(SubjectKnowledgeLevel.K0));
            Assert.That(unknown.Face.Certainty, Is.EqualTo(WantedCertainty.Hidden));

            Receive(knowledge, North, First, "first", kind, "description");
            Assert.That(knowledge.Read(North, Subject).K, Is.EqualTo(SubjectKnowledgeLevel.K1));
            Assert.That(knowledge.Read(North, Subject).Face.Certainty, Is.EqualTo(WantedCertainty.Faded));
            Receive(knowledge, North, First, "repeat", kind, "description");
            Assert.That(knowledge.Read(North, Subject).K, Is.EqualTo(SubjectKnowledgeLevel.K1));

            Receive(knowledge, North, Second, "second", kind, "description");
            var read = knowledge.Read(North, Subject);
            Assert.That(read.K, Is.EqualTo(SubjectKnowledgeLevel.K2));
            Assert.That(read.Face.Certainty, Is.EqualTo(WantedCertainty.Solid));
            Assert.That(read.ShowConfirmedFaceMark, Is.False);
        }

        [Test]
        public void StrongLeadRequiresIndependentCorroborationForConfirmation()
        {
            var knowledge = new PostKnowledge(Posts());
            Receive(knowledge, North, First, "placed-bait", PostIntelKind.L2, "bait");
            Receive(knowledge, North, Second, "unrelated", PostIntelKind.L4, "description");
            Assert.That(knowledge.Read(North, Subject).K, Is.EqualTo(SubjectKnowledgeLevel.K2));

            Receive(knowledge, North, Second, "witnessed-bait", PostIntelKind.L2, "bait");
            Assert.That(knowledge.Read(North, Subject).K, Is.EqualTo(SubjectKnowledgeLevel.K3));
            Assert.That(knowledge.Read(North, Subject).ShowConfirmedFaceMark, Is.True);
        }

        [Test]
        public void DirectLeadingProofConfirmsWithOneSource()
        {
            var knowledge = new PostKnowledge(Posts());
            Receive(knowledge, North, First, "chase", PostIntelKind.L1);
            var read = knowledge.Read(North, Subject);

            Assert.That(read.K, Is.EqualTo(SubjectKnowledgeLevel.K3));
            Assert.That(read.Face.Certainty, Is.EqualTo(WantedCertainty.Solid));
            Assert.That(read.ShowConfirmedFaceMark, Is.True);
            Assert.That(read.Face.Corroboration, Is.Null);
        }

        [Test]
        public void ASpokenDescriptionCanArriveThroughTheEncounterContract()
        {
            var knowledge = new PostKnowledge(Posts());
            var encounter = new AgentEncounter("description", First, default, Point, 1, 10, 1f, new[] { "coat" });
            var report = new AgentReport("report", First, null, encounter, null, 2, 10);
            var delivery = new ReportDelivery("delivery", report, "handoff", First, NorthCommander, 2, null);

            Assert.That(knowledge.AcceptReceipt(North, Subject, new ReportReceipt(delivery, 3), PostIntelKind.L4),
                Is.True);
            Assert.That(knowledge.Read(North, Subject).K, Is.EqualTo(SubjectKnowledgeLevel.K1));
        }

        [Test]
        public void MissedCheckInFadesUntilBodyDiscoveryArrives()
        {
            var knowledge = new PostKnowledge(Posts());
            var checkIn = new RoutineCheckIn("late", First, "patrol", South, "watch", "shift", Point, 1, 2);
            Assert.That(knowledge.RecordMissedCheckIn(Subject, checkIn), Is.True);
            Assert.That(knowledge.Read(South, Subject).Deaths.Certainty, Is.EqualTo(WantedCertainty.Faded));

            Receive(knowledge, South, Second, "discovery", PostIntelKind.Corpse);
            var read = knowledge.Read(South, Subject);
            Assert.That(read.Deaths.Certainty, Is.EqualTo(WantedCertainty.Solid));
            Assert.That(read.Deaths.Source.Value.Kind, Is.EqualTo(PostIntelKind.Corpse));
            Assert.That(read.K, Is.EqualTo(SubjectKnowledgeLevel.K0));
        }

        [Test]
        public void RestoredPostRemembersSourceAndCanCorroborateAfterContinue()
        {
            var knowledge = new PostKnowledge(Posts());
            Receive(knowledge, South, First, "tracks", PostIntelKind.TitanClue, "ravine");
            Receive(knowledge, South, First, "description", PostIntelKind.L4, "coat");

            var restored = PostKnowledge.Restore(Posts(), knowledge.CaptureSave());
            Assert.That(restored.Read(South, Subject).Face.Source.Value.OriginalObserver, Is.EqualTo(First));
            var replay = Receipt(SouthCommander, First, "tracks", PostIntelKind.TitanClue, "relay");
            Assert.That(restored.AcceptReceipt(South, Subject, replay, PostIntelKind.TitanClue, "ravine"), Is.False);

            Receive(restored, South, Second, "matching-tracks", PostIntelKind.TitanClue, "ravine");
            Assert.That(restored.Read(South, Subject).Titan.Certainty, Is.EqualTo(WantedCertainty.Solid));
            Assert.That(restored.Read(North, Subject).K, Is.EqualTo(SubjectKnowledgeLevel.K0));
        }

        [Test]
        public void SerializedSectionRetainsOriginalReporterAndMatchingClaim()
        {
            var knowledge = new PostKnowledge(Posts());
            Receive(knowledge, North, First, "tracks", PostIntelKind.TitanClue, "ravine");
            var saved = JsonUtility.FromJson<PostKnowledgeSaveSection>(JsonUtility.ToJson(knowledge.CaptureSave()));
            var restored = PostKnowledge.Restore(Posts(), saved);
            Receive(restored, North, Second, "matching-tracks", PostIntelKind.TitanClue, "ravine");

            var titan = restored.Read(North, Subject).Titan;
            Assert.That(titan.Certainty, Is.EqualTo(WantedCertainty.Solid));
            CollectionAssert.AreEquivalent(new[] { First, Second },
                new[] { titan.Source.Value.OriginalObserver, titan.Corroboration.Value.OriginalObserver });
        }

        [Test]
        public void LegacyCheckpointIsEmptyAndUnboundPostCannotLoad()
        {
            var empty = PostKnowledge.Restore(Posts(), null);
            Assert.That(empty.Read(North, Subject).Titan.Certainty, Is.EqualTo(WantedCertainty.Hidden));
            Receive(empty, South, First, "tracks", PostIntelKind.TitanClue);

            Assert.Throws<ArgumentException>(() => PostKnowledge.Restore(new[] { Posts()[0] }, empty.CaptureSave()));
        }

        private static CommandNode[] Posts() => new[]
        {
            new CommandNode(North, NorthCommander, "north-site", new[] { "patrol" }),
            new CommandNode(South, SouthCommander, "south-site", new[] { "patrol" })
        };

        private static void Receive(PostKnowledge knowledge, string post, AgentId observer, string id,
            PostIntelKind kind, string claim = null, bool trusted = false)
        {
            var receipt = Receipt(post == North ? NorthCommander : SouthCommander, observer, id, kind);
            Assert.That(knowledge.AcceptReceipt(post, Subject, receipt, kind, claim, trusted), Is.True);
        }

        private static ReportReceipt Receipt(AgentId recipient, AgentId observer, string id, PostIntelKind kind,
            string relayId = null)
        {
            bool direct = kind == PostIntelKind.TitanSighting;
            var evidence = new AgentEvidence(id, direct ? AgentEvidenceKind.ConfirmedSighting :
                AgentEvidenceKind.IndirectClue, "test-evidence", observer, direct ? new AgentId("titan") : default,
                Point, 0, StimulusChannel.Sight, 1, 1, 20);
            var report = new AgentReport("report-" + id, observer, evidence, null, null, 2, 20);
            var delivery = new ReportDelivery("delivery-" + (relayId ?? id), report, "handoff",
                relayId == null ? observer : new AgentId(relayId), recipient, 2, null);
            return new ReportReceipt(delivery, 3);
        }
    }
}
