using System.Collections.Generic;
using System.Linq;
using MochiGrove.PlayerMap.Runtime;
using MochiGrove.PlayerMap.Runtime.Knowledge;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.PlayerMap.Tests.EditMode.Knowledge
{
    public sealed class PlayerKnowledgeTests
    {
        private readonly List<KnowledgeRead> rows = new();
        private readonly List<KnowledgeMapMarker> markers = new();

        [Test]
        public void AnOldOrbReportAddsHistoryWithoutReplacingTheNewerSight()
        {
            var book = CreateBook();
            var seen = Sight("newer", "patrol", 7500, 7500);
            var relayed = Sight("older", "patrol", 6000, 8160, "report");
            Assert.That(book.Record(seen, 7500), Is.EqualTo(KnowledgeRecordResult.Recorded));
            Assert.That(book.RecordReceipt(new CommittedScoutReceipt("attempt", "report", "tuxedo", true, 8160),
                relayed, 8160), Is.EqualTo(KnowledgeRecordResult.Recorded));
            book.Collect(8160, rows);

            Assert.That(rows.Single(row => row.IsLatestForTrack).Entry.EntryId, Is.EqualTo("newer"));
            Assert.That(rows.Single(row => row.Entry.EntryId == "older").RadiusMeters, Is.EqualTo(42));
            Assert.That(rows.Single(row => row.Entry.EntryId == "older").ShowHeading, Is.False);
        }

        [Test]
        public void OnlyTheCommittedScoutReceiptForThisAttemptAndRecipientCanAddThePayload()
        {
            var book = CreateBook();
            var report = Sight("entry", "patrol", 8, 12, "report");
            Assert.That(book.Record(report, 12), Is.EqualTo(KnowledgeRecordResult.InvalidInput));
            Assert.That(book.RecordReceipt(new CommittedScoutReceipt("stale", "report", "tuxedo", true, 12),
                report, 12), Is.EqualTo(KnowledgeRecordResult.InvalidInput));
            Assert.That(book.RecordReceipt(new CommittedScoutReceipt("attempt", "report", "tabby", true, 12),
                report, 12), Is.EqualTo(KnowledgeRecordResult.InvalidInput));
            Assert.That(book.RecordReceipt(new CommittedScoutReceipt("attempt", "report", "tuxedo", false, 12),
                report, 12), Is.EqualTo(KnowledgeRecordResult.InvalidInput));
            var receipt = new CommittedScoutReceipt("attempt", "report", "tuxedo", true, 12);
            Assert.That(book.RecordReceipt(receipt, report, 11), Is.EqualTo(KnowledgeRecordResult.InvalidInput));
            Assert.That(book.Revision, Is.Zero);
            Assert.That(book.RecordReceipt(receipt, report, 12), Is.EqualTo(KnowledgeRecordResult.Recorded));
            Assert.That(book.RecordReceipt(receipt, Sight("relay-retry", "patrol", 8, 12, "report"), 14),
                Is.EqualTo(KnowledgeRecordResult.AlreadyRecorded));
            Assert.That(book.Revision, Is.EqualTo(1));
        }

        [Test]
        public void TwoReceiptsOfOneObservationKeepProvenanceAndDrawOneMarker()
        {
            var book = CreateBook();
            var first = Sight("a", null, 6, 12, "report-a", origin: "shared-sighting");
            var second = Sight("b", null, 6, 20, "report-b", origin: "shared-sighting");
            book.RecordReceipt(new CommittedScoutReceipt("attempt", "report-a", "tuxedo", true, 12), first, 12);
            book.RecordReceipt(new CommittedScoutReceipt("attempt", "report-b", "tuxedo", true, 20), second, 20);
            var map = new PlayerKnowledgeMap(book, key => key);
            map.CollectJournal(20, rows);
            map.CollectWorldMap(20, new KnowledgeMapFilter(), null, null, markers);
            Assert.That(rows.Select(row => row.Entry.ReceiptId), Is.EqualTo(new[] { "report-b", "report-a" }));
            Assert.That(markers.Single().EntryId, Is.EqualTo("a"));
        }

        [TestCase(1799, KnowledgeAge.Recent, true)]
        [TestCase(1800, KnowledgeAge.Stale, false)]
        [TestCase(7199, KnowledgeAge.Stale, false)]
        [TestCase(7200, KnowledgeAge.History, false)]
        public void AfterAWarpOrReloadTheOriginalObservationStillSetsTheAge(long elapsed, KnowledgeAge age,
            bool heading)
        {
            var book = CreateBook();
            book.Record(Sight("seen", "patrol", 100, 100), 100);
            var saved = book.Capture(100 + elapsed);

            Assert.That(PlayerKnowledge.TryRestore(saved, "attempt", "tuxedo", saved.CheckpointTick,
                Definitions(), out var restored), Is.True);
            restored.Collect(saved.CheckpointTick, rows);

            Assert.That(rows.Single().Age, Is.EqualTo(age));
            Assert.That(rows.Single().ShowHeading, Is.EqualTo(heading));
            Assert.That(rows.Single().Entry.ObservedTick, Is.EqualTo(100));
        }

        [Test]
        public void PatrolGoesToHistoryWhenErrorReachesTheCap()
        {
            var book = CreateBook();
            book.Record(Sight("seen", "patrol", 10, 10, radius: 149), 10);
            book.Collect(70, rows);
            Assert.That(rows.Single().RadiusMeters, Is.EqualTo(150));
            Assert.That(rows.Single().Age, Is.EqualTo(KnowledgeAge.History));

            new PlayerKnowledgeMap(book, key => key).CollectWorldMap(70, new KnowledgeMapFilter(), null, null, markers);
            Assert.That(markers, Is.Empty);
        }

        [Test]
        public void RumourWithoutClaimTimeDoesNotJoinOrReplaceTheObservedPatrol()
        {
            var book = CreateBook();
            book.Record(Sight("seen", "patrol", 2, 2), 2);
            var rumour = new KnowledgeEntry("talk", "guard", "patrol", null, "telling", null, "rumour.bridge",
                KnowledgeSource.Rumour, null, 9, 1, 0, Area(), null);
            book.Record(rumour, 9);
            var map = new PlayerKnowledgeMap(book, key => key);
            map.CollectWorldMap(20, new KnowledgeMapFilter(), null, null, markers);

            Assert.That(markers.Select(marker => marker.EntryId), Is.EquivalentTo(new[] { "talk", "seen" }));
            var claim = markers.Single(marker => marker.EntryId == "talk");
            Assert.That(claim.LineStyle, Is.EqualTo(MapLineStyle.Dotted));
            Assert.That(claim.Icon, Is.EqualTo(MapIcon.Area));
            Assert.That(claim.Area.LocalPointMeters, Is.Null);
            Assert.That(claim.Area.HeadingDegrees, Is.Null);
            Assert.That(claim.AgeTicks, Is.EqualTo(11));
        }

        [Test]
        public void EqualSightTimesUseTierThenConfidenceThenOrdinalId()
        {
            var book = CreateBook();
            book.Record(Sight("z-highest-confidence", "patrol", 5, 5, tier: 1, confidence: 1), 5);
            book.Record(Sight("c", "patrol", 5, 5, tier: 2, confidence: .7f), 5);
            book.Record(Sight("b", "patrol", 5, 5, tier: 2, confidence: .8f), 5);
            book.Record(Sight("a", "patrol", 5, 5, tier: 2, confidence: .8f), 5);
            book.Collect(5, rows);
            Assert.That(rows.Single(row => row.IsLatestForTrack).Entry.EntryId, Is.EqualTo("a"));
        }

        [Test]
        public void WrongAttemptAndConflictingSnapshotRowsFailBeforePublishingAnyLedger()
        {
            var seen = Sight("seen", "patrol", 10, 10);
            var duplicate = new KnowledgeSnapshot(KnowledgeSnapshot.CurrentVersion, "attempt", "tuxedo", 10,
                new[] { seen, seen });
            Assert.That(PlayerKnowledge.TryRestore(duplicate, "other", "tuxedo", 10, Definitions(),
                out var wrongAttempt), Is.False);
            Assert.That(wrongAttempt, Is.Null);
            Assert.That(PlayerKnowledge.TryRestore(duplicate, "attempt", "tuxedo", 10, Definitions(),
                out var corrupt), Is.False);
            Assert.That(corrupt, Is.Null);
        }

        [Test]
        public void TheJournalRetainsOldEvidenceWhenItsKindOrOriginalTimeIsMissing()
        {
            var book = CreateBook();
            var old = new KnowledgeEntry("legacy:one", "removed-kind", null, null, null, null, "note.old",
                KnowledgeSource.Legacy, null, 10, 0, 0, null, null);
            Assert.That(book.Record(old, 10), Is.EqualTo(KnowledgeRecordResult.Recorded));
            var map = new PlayerKnowledgeMap(book, key => key);
            map.CollectJournal(100, rows);
            map.CollectWorldMap(100, new KnowledgeMapFilter(), null, null, markers);

            Assert.That(rows.Single().Entry.ObservedTick, Is.Null);
            Assert.That(rows.Single().AgeTicks(100), Is.EqualTo(90));
            Assert.That(rows.Single().Entry.DetailKey, Is.EqualTo("note.old"));
            Assert.That(markers, Is.Empty);
        }

        internal static PlayerKnowledge CreateBook() => new("attempt", "tuxedo", Definitions());

        internal static KnowledgeKindDefinition[] Definitions() => new[]
        {
            // TODO(author): values for the SD6 test fixture.
            new KnowledgeKindDefinition("guard", "actor.guard", MapAffiliation.Guard, MapIcon.Person,
                "guard", true, 1800, 7200, 1, 150),
            new KnowledgeKindDefinition("tracks", "actor.tracks", MapAffiliation.Unknown, MapIcon.Trace,
                "tracks", false, 1800, 7200, 0, 150),
            new KnowledgeKindDefinition("animal", "actor.animal", MapAffiliation.Wildlife, MapIcon.Animal,
                "animal", true, 1800, 7200, 1, 150, "species")
        };

        internal static KnownArea Area(float x = 0, float radius = 6) =>
            new("bridge", new Vector3(x, 0, 0), radius, 90);

        internal static KnowledgeEntry Sight(string id, string track, long observed, long acquired,
            string receipt = null, float radius = 6, string origin = null, byte tier = 2, float confidence = 1) =>
            new(id, "guard", track, receipt == null ? "tuxedo" : "tabby", origin ?? id, receipt, "note.sighting",
                receipt == null ? KnowledgeSource.Direct : KnowledgeSource.DeliveredReport,
                observed, acquired, confidence, tier, Area(radius: radius), null);
    }
}
