using System.Collections.Generic;
using MochiGrove.PlayerMap.Runtime;
using MochiGrove.PlayerMap.Runtime.Knowledge;
using NUnit.Framework;

namespace MochiGrove.PlayerMap.Tests.EditMode.Knowledge
{
    public sealed class OrbAndActingTests
    {
        [Test]
        public void OrbTelemetryFollowsTheCarrierAndAnElapsedEtaDoesNotDeliverTheReport()
        {
            var book = PlayerKnowledgeTests.CreateBook();
            var orbMap = new ScoutOrbMap("attempt", "tuxedo", "tabby");
            var filter = new KnowledgeMapFilter();
            var starting = new ScoutOrbPacket("attempt", "report", "tabby", "tuxedo", ScoutOrbPacketStatus.InTransit,
                5, 5, 305, PlayerKnowledgeTests.Area(x: 1));
            Assert.That(orbMap.TryProject(starting, 5, filter, out var inFlight), Is.True);
            Assert.That(inFlight.RemainingTicks, Is.EqualTo(300));
            Assert.That(inFlight.Position.Value.LocalPointMeters.Value.x, Is.EqualTo(1));

            var approaching = new ScoutOrbPacket("attempt", "report", "tabby", "tuxedo", ScoutOrbPacketStatus.InTransit,
                5, 5, 305, PlayerKnowledgeTests.Area(x: 90));
            Assert.That(orbMap.TryProject(approaching, 307, filter, out var overdue), Is.True);
            Assert.That(overdue.Position.Value.LocalPointMeters.Value.x, Is.EqualTo(90));
            Assert.That(overdue.RemainingTicks, Is.Zero);
            Assert.That(overdue.DeliveredTick, Is.Null);
            Assert.That(book.Revision, Is.Zero);

            var delivered = new ScoutOrbPacket("attempt", "report", "tabby", "tuxedo", ScoutOrbPacketStatus.Delivered,
                5, 308, null, null);
            var receipt = new CommittedScoutReceipt("attempt", "report", "tuxedo", true, 308);
            var payload = PlayerKnowledgeTests.Sight("patrol", "patrol", 2, 308, "report");
            Assert.That(book.RecordReceipt(receipt, payload, 308), Is.EqualTo(KnowledgeRecordResult.Recorded));
            Assert.That(orbMap.TryProject(delivered, 308, filter, out var arrived), Is.True);
            Assert.That(arrived.DeliveredTick, Is.EqualTo(308));
            Assert.That(arrived.ReportId, Is.EqualTo(payload.ReceiptId));
        }

        [Test]
        public void OutgoingPacketCanBeLostAndOnlyTheParticipantsSeeTheFlight()
        {
            var orbMap = new ScoutOrbMap("attempt", "tuxedo", "tabby");
            var filter = new KnowledgeMapFilter();
            var lost = new ScoutOrbPacket("attempt", "reply", "tuxedo", "tabby", ScoutOrbPacketStatus.Lost,
                5, 10, 305, PlayerKnowledgeTests.Area());
            Assert.That(orbMap.TryProject(lost, 10, filter, out var view), Is.True);
            Assert.That(view.Outgoing, Is.True);
            Assert.That(view.RemainingTicks, Is.Null);
            Assert.That(view.DeliveredTick, Is.Null);
            Assert.That(view.Status, Is.EqualTo(ScoutOrbPacketStatus.Lost));
            var unrelated = new ScoutOrbPacket("attempt", "reply", "tuxedo", "guard", ScoutOrbPacketStatus.InTransit,
                5, 5, 305, PlayerKnowledgeTests.Area());
            Assert.That(orbMap.TryProject(unrelated, 10, filter, out _), Is.False);
            filter.ShowPackets = false;
            Assert.That(orbMap.TryProject(lost, 10, filter, out _), Is.False);
        }

        [Test]
        public void TheCornerNoticeAppearsOnceAfterTheCivilianReportCommits()
        {
            var stream = new CornerNotifications();
            var view = new List<CornerNotice>();
            var notice = new CornerNotice("report-id", CornerNotifications.CivilianReportedToGuardsKey, 20, 5);
            Assert.That(stream.Record(notice, 19), Is.False);
            Assert.That(stream.Record(notice, 20), Is.True);
            Assert.That(stream.Record(notice, 21), Is.False);
            stream.Collect(24, view);
            Assert.That(view.Count, Is.EqualTo(1));
            Assert.That(view[0].TextKey, Is.EqualTo(CornerNotifications.CivilianReportedToGuardsKey));
            stream.Collect(25, view);
            Assert.That(view, Is.Empty);
            Assert.That(new CornerNotifications(restoredThroughTick: 21).Record(notice, 22), Is.False);
        }

        [Test]
        public void RebindingTheActingPaletteDoesNotUseTabAndSelectingPublishesATimedSightCandidate()
        {
            // TODO(author): fixture input, reaction duration and signal IDs.
            var acting = new PlayerActing(new[]
            {
                new ActingReactionDefinition("panic", "reaction.panic", "acting", "panic", 8)
            });
            Assert.That(acting.TryOpenPalette("QuickWheel", "<Keyboard>/tab", true), Is.False);
            Assert.That(acting.TryOpenPalette(PlayerActing.OpenActionName, "/Keyboard/tab", true), Is.False);
            Assert.That(PlayerActing.CanBindControl("<Keyboard>/#(Tab)"), Is.False);
            Assert.That(acting.TryOpenPalette(PlayerActing.OpenActionName, "<Keyboard>/p", false), Is.False);
            Assert.That(acting.TryOpenPalette(PlayerActing.OpenActionName, "<Keyboard>/p", true), Is.True);
            Assert.That(acting.TryReadSightCandidate(20, out _), Is.False);
            Assert.That(acting.TryAct("panic", 20, true), Is.True);
            Assert.That(acting.TryReadSightCandidate(19, out _), Is.False);
            Assert.That(acting.TryReadSightCandidate(27, out var signal), Is.True);
            Assert.That(signal.SignalId, Is.EqualTo("acting"));
            Assert.That(signal.QualifierId, Is.EqualTo("panic"));
            Assert.That(acting.TryReadSightCandidate(28, out _), Is.False);

            Assert.That(acting.TryOpenPalette(PlayerActing.OpenActionName, "<Gamepad>/dpad/up", true), Is.True);
            Assert.That(acting.TryAct("panic", 29, true), Is.True);
            acting.Interrupt(30);
            Assert.That(acting.TryReadSightCandidate(30, out _), Is.False);
        }
    }
}
