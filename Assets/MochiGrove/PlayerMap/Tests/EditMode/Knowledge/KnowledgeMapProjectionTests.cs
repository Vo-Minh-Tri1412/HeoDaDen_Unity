using System.Collections.Generic;
using System.Linq;
using MochiGrove.PlayerMap.Runtime;
using MochiGrove.PlayerMap.Runtime.Knowledge;
using NUnit.Framework;
using UnityEngine;
using static MochiGrove.PlayerMap.Tests.EditMode.Knowledge.PlayerKnowledgeTests;

namespace MochiGrove.PlayerMap.Tests.EditMode.Knowledge
{
    public sealed class KnowledgeMapProjectionTests
    {
        private readonly List<KnowledgeRead> journal = new();
        private readonly List<KnowledgeMapMarker> markers = new();

        [Test]
        public void ReadingTheMidnightRouteGivesTheDisclosedWindowAndNoFutureSighting()
        {
            var book = CreateBook();
            var points = new[] { Vector3.zero, Vector3.forward };
            var route = Disclosure("read", "archive", "v1", null, 9, new KnownRouteSegment(points));
            points[1] = Vector3.up;
            book.Record(route, 9);
            book.Record(Sight("seen", "patrol", 9, 9), 9);
            var map = new PlayerKnowledgeMap(book, key => key);
            var filter = new KnowledgeMapFilter();

            map.CollectWorldMap(10, filter, 5, null, markers);
            var prediction = markers.Single(marker => marker.LineStyle == MapLineStyle.Dashed);
            Assert.That(prediction.Affiliation, Is.EqualTo(MapAffiliation.Guard));
            Assert.That(prediction.HoverWindow.Value.StartMinute, Is.EqualTo(1425));
            Assert.That(prediction.HoverWindow.Value.EndMinute, Is.EqualTo(15));
            Assert.That(prediction.HoverWindow.Value.TryGetStartDay(4, 5, out long startDay), Is.True);
            Assert.That(startDay, Is.EqualTo(3));
            Assert.That(prediction.Route.Points[1], Is.EqualTo(Vector3.forward));

            map.CollectWorldMap(10, filter, 15, null, markers);
            Assert.That(markers.Single().EntryId, Is.EqualTo("seen"));
            Assert.That(markers.Single().LineStyle, Is.EqualTo(MapLineStyle.Dotted));
        }

        [Test]
        public void AReplacementFromOneSourceKeepsTheOtherSourcesVersionAndTheJournal()
        {
            var book = CreateBook();
            book.Record(Disclosure("first", "archive", "v1", null, 3), 3);
            book.Record(Disclosure("other-source", "traveller", "v1", null, 4), 4);
            book.Record(Disclosure("new-edition", "archive", "v2", "v1", 6), 6);
            var map = new PlayerKnowledgeMap(book, key => key);

            map.CollectWorldMap(6, new KnowledgeMapFilter(), 5, null, markers);
            map.CollectJournal(6, journal);
            Assert.That(markers.Select(marker => marker.EntryId), Is.EquivalentTo(new[] { "other-source", "new-edition" }));
            Assert.That(journal.Single(row => row.IsSuperseded).Entry.EntryId, Is.EqualTo("first"));
            Assert.That(journal.Count, Is.EqualTo(3));
        }

        [Test]
        public void WatchingThroughTheScoutOrbShowsASolidCurrentPointUntilSightEnds()
        {
            var book = CreateBook();
            var sensor = new KnowledgeEntry("scout-sample", "guard", "patrol", "orb", "sample", null, "note.sighting",
                KnowledgeSource.ScoutSensor, 4, 4, 1, 2, Area(), null);
            book.Record(sensor, 4);
            var lateWhileWatching = Sight("report-while-watching", "patrol", 5, 6, "report");
            book.RecordReceipt(new CommittedScoutReceipt("attempt", "report", "tuxedo", true, 6),
                lateWhileWatching, 6);
            var sight = new Dictionary<string, KnowledgeSightSample>
            {
                ["sample"] = new(10, Area(x: 12, radius: 0))
            };
            Assert.That(book.RememberSight("sample", sight["sample"], 10), Is.True);
            var map = new PlayerKnowledgeMap(book, key => key);
            var filter = new KnowledgeMapFilter();
            map.CollectWorldMap(10, filter, null, sight, markers);
            Assert.That(markers.Single().LineStyle, Is.EqualTo(MapLineStyle.Solid));
            Assert.That(markers.Single().Area.LocalPointMeters.Value.x, Is.EqualTo(12));
            Assert.That(markers.Single().QuestionMark, Is.False);

            map.CollectWorldMap(11, filter, null, sight, markers);
            Assert.That(markers.Single().LineStyle, Is.EqualTo(MapLineStyle.Dotted));
            Assert.That(markers.Single().EntryId, Is.EqualTo("scout-sample"));
            Assert.That(markers.Single().Area.LocalPointMeters.Value.x, Is.EqualTo(12));
            Assert.That(markers.Single().AgeTicks, Is.EqualTo(1));
        }

        [Test]
        public void TheLastQualifiedSightSurvivesReloadWithoutAddingEvidenceOrRestoringLiveSight()
        {
            var book = CreateBook();
            book.Record(Sight("seen", "patrol", 1, 1), 1);
            var sample = new KnowledgeSightSample(5, Area(x: 24, radius: 3));
            Assert.That(book.RememberSight("unseen", sample, 5), Is.False);
            Assert.That(book.RememberSight("seen", sample, 4), Is.False);
            Assert.That(book.RememberSight("seen", sample, 5), Is.True);
            Assert.That(book.RememberSight("seen", new KnowledgeSightSample(4, Area()), 6), Is.False);
            var saved = book.Capture(6);
            Assert.That(PlayerKnowledge.TryRestore(saved, "attempt", "tuxedo", 6, Definitions(), out var restored),
                Is.True);
            var map = new PlayerKnowledgeMap(restored, key => key);
            map.CollectJournal(6, journal);
            map.CollectWorldMap(6, new KnowledgeMapFilter(), null, null, markers);
            Assert.That(journal.Single().Entry.ObservedTick, Is.EqualTo(1));
            Assert.That(journal.Single().LatestObservedTick, Is.EqualTo(5));
            Assert.That(markers.Single().Area.LocalPointMeters.Value.x, Is.EqualTo(24));
            Assert.That(markers.Single().LineStyle, Is.EqualTo(MapLineStyle.Dotted));
        }

        [Test]
        public void SearchingUsesDisclosedNamesAndGroupsAndLayersCanHideTheirMarkers()
        {
            var book = CreateBook();
            var guard = new KnowledgeEntry("guard", "guard", "patrol", "eyes", "guard", null, "note.sighting",
                KnowledgeSource.Direct, 1, 1, 1, 2, Area(), null, new KnowledgeDetails(groupKey: "group.watch"));
            var tracks = new KnowledgeEntry("tracks", "tracks", null, "eyes", "tracks", null, "note.track",
                KnowledgeSource.Direct, 1, 1, 1, 2, Area(), null);
            book.Record(guard, 1);
            book.Record(tracks, 1);
            var map = new PlayerKnowledgeMap(book, key => key == "group.watch" ? "Bridge Watch" : key);
            var filter = new KnowledgeMapFilter { Search = "bridge watch" };

            map.CollectWorldMap(1, filter, null, null, markers);
            Assert.That(markers.Single().EntryId, Is.EqualTo("guard"));
            filter.Search = null;
            filter.SetAffiliationVisible(MapAffiliation.Guard, false);
            map.CollectWorldMap(1, filter, null, null, markers);
            Assert.That(markers.Single().Icon, Is.EqualTo(MapIcon.Trace));
            filter.ShowTraces = false;
            map.CollectWorldMap(1, filter, null, null, markers);
            Assert.That(markers, Is.Empty);
            filter.SetAffiliationVisible(MapAffiliation.Guard, true);
            filter.SetSourceVisible(KnowledgeSource.Direct, false);
            map.CollectWorldMap(1, filter, null, null, markers);
            Assert.That(markers, Is.Empty);
        }

        [Test]
        public void WildlifeMarkerAppearsOnlyOnceTheSpeciesHasBeenDisclosed()
        {
            var book = CreateBook();
            var animal = new KnowledgeEntry("animal", "animal", null, "eyes", "animal", null, "note.sighting",
                KnowledgeSource.Direct, 1, 1, 1, 2, Area(), null);
            book.Record(animal, 1);
            var map = new PlayerKnowledgeMap(book, key => key);
            var filter = new KnowledgeMapFilter();
            map.CollectWorldMap(1, filter, null, null, markers);
            Assert.That(markers, Is.Empty);

            var lore = new KnowledgeEntry("field-guide", "lore", null, "book", "chapter", null, "note.lore",
                KnowledgeSource.LearnedRoutine, null, 3, 1, 0, null, null, new KnowledgeDetails(revealsSpeciesId: "species"));
            book.Record(lore, 3);
            map.CollectWorldMap(3, filter, null, null, markers);
            Assert.That(markers.Single().Affiliation, Is.EqualTo(MapAffiliation.Wildlife));
        }

        [Test]
        public void MinimapOnlyKeepsRecentNearbyEvidenceInTheKnownRegion()
        {
            var book = CreateBook();
            book.Record(Sight("too-old", "old-patrol", 1, 1), 1);
            book.Record(Sight("near", "patrol", 1900, 1900), 1900);
            book.Record(Disclosure("expected", "archive", "v1", null, 1900), 1900);
            var map = new PlayerKnowledgeMap(book, key => key);

            map.CollectMinimap(1900, new KnowledgeMapFilter(), "bridge", Vector3.zero, 25, null, markers);
            Assert.That(markers.Single().EntryId, Is.EqualTo("near"));
            map.CollectMinimap(1900, new KnowledgeMapFilter(), "river", Vector3.zero, 25, null, markers);
            Assert.That(markers, Is.Empty);
        }

        private static KnowledgeEntry Disclosure(string id, string source, string edition, string previousEdition,
            long tick, KnownRouteSegment route = null) =>
            new(id, "guard", "patrol", source, id, null, "note.schedule", KnowledgeSource.LearnedRoutine,
                null, tick, 1, 0, Area(), new KnownRoutineWindow("disclosure", edition, previousEdition,
                    "routine", "block", "route", 1425, 15), new KnowledgeDetails(route: route));
    }
}
