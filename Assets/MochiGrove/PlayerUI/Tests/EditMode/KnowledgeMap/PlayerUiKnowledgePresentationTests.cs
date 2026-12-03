using System.Collections.Generic;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.PlayerMap.Runtime;
using MochiGrove.PlayerMap.Runtime.Knowledge;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.PlayerUI.Tests.EditMode.KnowledgeMap
{
    public sealed class PlayerUiKnowledgePresentationTests
    {
        private StringTable original;

        [SetUp]
        public void UseDefaultCopy()
        {
            original = GameStrings.Current;
            GameStrings.Use(StringTable.Empty);
        }

        [TearDown]
        public void RestoreCopy() => GameStrings.Use(original);

        [Test]
        public void CurrentGuardSightUsesSolidRedAndStaleSightFadesToDottedWithItsHonestAge()
        {
            var book = Book();
            var area = new KnownArea("coast", new Vector3(1, 0, 2), 0, null);
            book.Record(new KnowledgeEntry("sight", "guard", "patrol", "tuxedo", "guard-1", null,
                "notice.sighting", KnowledgeSource.Direct, 0, 0, 1, 2, area, null), 0);
            var map = new PlayerKnowledgeMap(book, key => key);
            var filter = new KnowledgeMapFilter();
            var rows = new List<KnowledgeMapMarker>();
            var sight = new Dictionary<string, KnowledgeSightSample> { ["guard-1"] = new(0, area) };

            map.CollectWorldMap(0, filter, null, sight, rows);
            var current = rows.Single();
            map.CollectWorldMap(7200, filter, null, sight, rows);
            var stale = rows.Single();

            var red = PlayerUiKnowledgePresentation.AffiliationColor(current.Affiliation);
            Assert.That(red.r, Is.GreaterThan(red.g));
            Assert.That(red.r, Is.GreaterThan(red.b));
            Assert.That(PlayerUiKnowledgePresentation.Opacity(current), Is.EqualTo(1));
            Assert.That(PlayerUiKnowledgePresentation.Opacity(stale), Is.EqualTo(.5));
            Assert.That(PlayerUiKnowledgePresentation.StrokePattern(current.LineStyle).Gap, Is.Zero);
            Assert.That(PlayerUiKnowledgePresentation.StrokePattern(stale.LineStyle).Ink, Is.EqualTo(2));
            Assert.That(PlayerUiKnowledgePresentation.MarkerTooltip(stale), Does.Contain("Seen 2 min ago").And.Contain("?"));
        }

        [Test]
        public void PreviewSearchAndLayersChangeTheDisclosedMapWhileTheJournalRetainsTheEntry()
        {
            var book = Book();
            var window = new KnownRoutineWindow("disclosure", "edition", null, "patrol", "gate", "route", 1425, 15);
            var details = new KnowledgeDetails(groupKey: "group.night",
                route: new KnownRouteSegment(new[] { new Vector3(1, 0, 2), new Vector3(3, 0, 4) }));
            var area = new KnownArea("coast", new Vector3(1, 0, 2), 0, null);
            book.Record(new KnowledgeEntry("schedule", "guard", "patrol", "archive", "guard-1", null,
                "notice.schedule", KnowledgeSource.LearnedRoutine, null, 3, 1, 2, area, window, details), 3);
            var map = new PlayerKnowledgeMap(book, key => key == "group.night" ? "Night watch" : key);
            var filter = new KnowledgeMapFilter { Search = "night" };
            var rows = new List<KnowledgeMapMarker>();

            map.CollectWorldMap(10, filter, 5, null, rows);
            var route = rows.Single();
            Assert.That(PlayerUiKnowledgePresentation.StrokePattern(route.LineStyle).Ink, Is.EqualTo(10));
            Assert.That(PlayerUiKnowledgePresentation.IconSymbol(route.Icon),
                Is.Not.EqualTo(PlayerUiKnowledgePresentation.IconSymbol(MapIcon.Area)));
            Assert.That(PlayerUiKnowledgePresentation.MarkerTooltip(route), Does.Contain("23:45–00:15"));

            map.CollectWorldMap(10, filter, 15, null, rows);
            Assert.That(rows, Is.Empty);
            filter.SetSourceVisible(KnowledgeSource.LearnedRoutine, false);
            map.CollectWorldMap(10, filter, 5, null, rows);
            Assert.That(rows, Is.Empty);

            var journal = new List<KnowledgeRead>();
            map.CollectJournal(10, journal);
            var entry = journal.Single().Entry;
            string text = PlayerUiKnowledgePresentation.JournalText(entry, map.NameKey(entry), tick => $"day 1 / {tick}",
                "Archive");
            Assert.That(text, Does.Contain("notice.schedule").And.Contain("Archive").And.Contain("day 1 / 3"));
        }

        [TestCase(ScoutOrbPacketStatus.InTransit, false, 30L, "ETA 0:01", false)]
        [TestCase(ScoutOrbPacketStatus.InTransit, false, 90L, "ETA elapsed", false)]
        [TestCase(ScoutOrbPacketStatus.Delivered, false, 90L, "Delivered · tick 10", true)]
        [TestCase(ScoutOrbPacketStatus.Delivered, true, 90L, "Delivered · tick 10", false)]
        [TestCase(ScoutOrbPacketStatus.Lost, false, 90L, "Lost or intercepted", false)]
        public void PacketCopyAndLetterAccessFollowCommittedStatus(ScoutOrbPacketStatus status, bool outgoing,
            long tick, string expected, bool readable)
        {
            var orbs = new ScoutOrbMap("attempt", "tuxedo", "tabby");
            var packet = new ScoutOrbPacket("attempt", "letter", outgoing ? "tuxedo" : "tabby",
                outgoing ? "tabby" : "tuxedo", status, 0, 10, 85, null);
            Assert.That(orbs.TryProject(packet, tick, new KnowledgeMapFilter(), out var view), Is.True);
            Assert.That(PlayerUiKnowledgePresentation.PacketText(view, value => $"tick {value}"), Does.Contain(expected));
            Assert.That(PlayerUiKnowledgePresentation.CanReadLetter(view), Is.EqualTo(readable));
        }

        [Test]
        public void PacketStatusUsesTheActiveGameStringTable()
        {
            GameStrings.Use(new StringTable(new Dictionary<string, string>
            {
                ["ui.knowledge.orb_incoming"] = "Cầu mang tin đến",
                ["ui.knowledge.orb_eta_elapsed"] = "Quá giờ dự kiến"
            }));
            var orbs = new ScoutOrbMap("attempt", "tuxedo", "tabby");
            var packet = new ScoutOrbPacket("attempt", "letter", "tabby", "tuxedo",
                ScoutOrbPacketStatus.InTransit, 0, 0, 30, null);
            Assert.That(orbs.TryProject(packet, 60, new KnowledgeMapFilter(), out var view), Is.True);
            Assert.That(PlayerUiKnowledgePresentation.PacketText(view, tick => tick.ToString()),
                Is.EqualTo("Cầu mang tin đến\nQuá giờ dự kiến"));
        }

        private static PlayerKnowledge Book()
        {
            // TODO(author): illustrative test thresholds, not an authored guard profile.
            var guard = new KnowledgeKindDefinition("guard", "name.guard", MapAffiliation.Guard, MapIcon.Person,
                "map_guard", true, 3600, 14400, 0, 100);
            return new PlayerKnowledge("attempt", "tuxedo", new[] { guard });
        }
    }
}
