using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Companions;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Information
{
    public sealed class CompanionDeliveryTests
    {
        private static readonly AgentId Scout = new("scout"), Player = new("player"), Other = new("other");
        private static readonly AgentWorldPoint Site = new("bridge", Vector3.one);
        private CompanionDeliveryWorld world;
        private CompanionReportRoutes routes;
        private ReportChannel remote, local;
        private AgentReportDelivery delivery;

        [SetUp]
        public void SetUp()
        {
            world = new CompanionDeliveryWorld { Scout = Scout, Recipient = Player };
            routes = Routes(true);
            remote = ScriptableObject.CreateInstance<ReportChannel>();
            local = ScriptableObject.CreateInstance<ReportChannel>();
            // TODO(author) Scout channel and marker fixture tuning.
            JsonUtility.FromJsonOverwrite("{\"id\":\"scout-map\",\"rangeMeters\":500,\"delayTicks\":300,\"lifetimeTicks\":3600}", remote);
            JsonUtility.FromJsonOverwrite("{\"id\":\"meeting\",\"rangeMeters\":4,\"delayTicks\":0,\"lifetimeTicks\":60}", local);
            delivery = new AgentReportDelivery(routes, new[] { remote, local });
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(remote);
            Object.DestroyImmediate(local);
        }

        [TestCase(499, true)]
        [TestCase(500, true)]
        [TestCase(501, false)]
        public void RemoteRangeIsInclusiveAtSendAndDelayUsesActualSendTick(int distance, bool sentInitially)
        {
            world.Separation = Vector3.up * distance;
            var report = ScoutReport("report", 0);
            delivery.TryQueue(Route("remote", report, Player, 10));
            delivery.Step(10);
            world.Separation = Vector3.up * 499;
            delivery.Step(309);
            Assert.That(delivery.TryGetReceipt("report", Player, out _), Is.False);
            delivery.Step(310);
            Assert.That(delivery.TryGetReceipt("report", Player, out _), Is.EqualTo(sentInitially));
            delivery.Step(609);
            Assert.That(delivery.TryGetReceipt("report", Player, out var receipt), Is.True);
            Assert.That(receipt.ReceivedTick, Is.EqualTo(sentInitially ? 310 : 609));
        }

        [TestCase(3599, true)]
        [TestCase(3600, false)]
        public void AQueuedReportKeepsItsOriginalArrivalAndExpiresAtTheBoundary(int reenter, bool delivered)
        {
            world.Separation = Vector3.right * 499;
            delivery.TryQueue(Route("remote", ScoutReport("report", 0), Player, 0));
            delivery.Step(0);
            world.Separation = Vector3.right * 501;
            delivery.Step(300);
            var restored = Restore(300);
            world.Separation = Vector3.right * 500;
            restored.Step(reenter);
            Assert.That(restored.TryGetReceipt("report", Player, out var receipt), Is.EqualTo(delivered));
            Assert.That(restored.TryGetReceipt("report", Other, out _), Is.False);
            if (delivered)
                Assert.That(receipt.ReceivedTick, Is.EqualTo(reenter));
        }

        [Test]
        public void FailedMeetingRetainsRemoteTransitAndAnActualMeetingWinsExactlyOnce()
        {
            var report = ScoutReport("report", 0);
            var remoteRoute = Route("remote", report, Player, 0);
            delivery.TryQueue(remoteRoute);
            delivery.Step(0);
            var handoff = Route("handoff", report, Player, 10, "meeting");
            world.Meeting = true;
            world.Separation = Vector3.right * 5;
            Assert.That(delivery.TryReplacePending("remote", handoff, 10), Is.False);
            Assert.That(delivery.CaptureSnapshot().Pending[0].ReceiveFromTick, Is.EqualTo(300));

            var receipts = new List<ReportReceipt>();
            delivery.Received += receipts.Add;
            world.Separation = Vector3.one;
            Assert.That(delivery.TryReplacePending("remote", handoff, 10), Is.True);
            Assert.That(delivery.TryReplacePending("remote", handoff, 10), Is.False);
            delivery.Step(10);
            Assert.That(Restore(10).TryGetReceipt("report", Player, out var receipt), Is.True);
            Assert.That(receipt.Delivery.DeliveryId, Is.EqualTo("handoff"));
            delivery.Step(300);
            Assert.That(receipts, Has.Count.EqualTo(1));
        }

        [Test]
        public void LosingCourierDiscardsPendingButDoesNotEraseReceivedReports()
        {
            delivery.TryQueue(Route("first", ScoutReport("first", 0), Player, 0));
            delivery.TryQueue(Route("lost", ScoutReport("lost", 10), Player, 10));
            delivery.Step(0);
            delivery.Step(300);
            Assert.That(delivery.CancelCourier(Scout), Is.EqualTo(1));
            delivery.Step(310);
            Assert.That(delivery.TryGetReceipt("first", Player, out _), Is.True);
            Assert.That(delivery.TryGetReceipt("lost", Player, out _), Is.False);
        }

        [Test]
        public void NoticeNeedsAnAuthorizedRecipientAndKeepsItsPurposeAndPayloadAcrossPersistence()
        {
            var notice = new CompanionNotice("arrival", "check", "job", "companion.arrived", Scout, Site, 5, 0);
            var report = new AgentReport("notice", Scout, null, null, null, 0, 3600, notice);
            var noStatus = new AgentReportDelivery(Routes(false), new[] { remote, local });
            Assert.That(noStatus.TryQueue(Route("blocked", report, Player, 0)), Is.False);
            Assert.That(delivery.TryQueue(Route("wrong", report, Other, 0)), Is.False);
            var mixed = new AgentReport("mixed", Scout, null, null, "check-in", 0, 3600, notice);
            Assert.That(delivery.TryQueue(Route("mixed", mixed, Player, 0)), Is.False);
            Assert.That(delivery.TryQueue(Route("status", report, Player, 0)), Is.True);
            delivery.Step(0);
            delivery = Restore(0);
            delivery.Step(300);
            Assert.That(delivery.TryGetReceipt("notice", Player, out var receipt), Is.True);
            Assert.That(receipt.Delivery.Report.Notice.Value.ReasonId, Is.EqualTo("companion.arrived"));
            Assert.That(receipt.Delivery.Report.Notice.Value.RadiusMeters, Is.EqualTo(5));
        }

        [Test]
        public void MapUsesOnlyCommittedReceiptsAndRanksMarkersByObservationAge()
        {
            var knowledge = new CompanionMapKnowledge(Player, Scout, delivery, routes.IsCompanionChannel, _ => 1, 1800, 7200);
            var old = ScoutReport("old", 0);
            var recent = ScoutReport("recent", 60);
            var early = Route("early", recent, Player, 60);
            Assert.That(knowledge.TryConsume(new ReportReceipt(early, 60)), Is.False);
            delivery.TryQueue(early);
            delivery.TryQueue(Route("late", old, Player, 120));
            delivery.Step(60);
            delivery.Step(120);
            delivery.Step(360);
            delivery.Step(420);
            Assert.That(delivery.TryGetReceipt("recent", Player, out var first), Is.True);
            Assert.That(delivery.TryGetReceipt("old", Player, out var second), Is.True);
            Assert.That(knowledge.TryConsume(new ReportReceipt(Route("early", recent, Other, 60), 360)), Is.False);
            Assert.That(knowledge.TryConsume(first), Is.True);
            Assert.That(knowledge.TryConsume(first), Is.False);
            Assert.That(knowledge.TryConsume(second), Is.True);
            var latest = new List<CompanionMapMarker>();
            knowledge.CollectLatest(780, latest);
            Assert.That(latest, Has.Count.EqualTo(1));
            Assert.That(latest[0].ObservationId, Is.EqualTo("recent"));
            Assert.That(latest[0].RadiusMeters, Is.EqualTo(20f));
            Assert.That(latest[0].ObservedTick, Is.EqualTo(60));
            Assert.That(latest[0].ReceivedTick, Is.EqualTo(360));
            Assert.That(knowledge.TryReadHistory("old", 1800, out var historic), Is.True);
            Assert.That(historic.IsStale, Is.True);
            Assert.That(historic.HistoryOnly, Is.False);
            Assert.That(knowledge.TryReadHistory("old", 7200, out var afterDeath), Is.True);
            Assert.That(afterDeath.HistoryOnly, Is.True);
            Assert.That(afterDeath.DisplayLocation, Is.Null);
        }

        [Test]
        public void AnonymousScoutClueRemainsAnonymousAfterReceipt()
        {
            var knowledge = new CompanionMapKnowledge(Player, Scout, delivery, routes.IsCompanionChannel,
                _ => 0, 1800, 7200, kind => kind == "movement-rumor");
            var evidence = new AgentEvidence("unknown", AgentEvidenceKind.IndirectClue, "movement-rumor", Scout, default,
                Site, 50, StimulusChannel.Hearing, .4f, 0, 120);
            var report = new AgentReport("unknown", Scout, evidence, null, null, 0, 3600);
            delivery.Received += receipt => knowledge.TryConsume(receipt);
            delivery.TryQueue(Route("remote", report, Player, 0));
            delivery.Step(0);
            delivery.Step(300);
            Assert.That(knowledge.TryReadHistory("unknown", 300, out var marker), Is.True);
            Assert.That(marker.RecognizedSubject.IsValid, Is.False);
            Assert.That(marker.IsRumor, Is.True);
        }

        private AgentReportDelivery Restore(long tick)
        {
            var data = new CompanionDeliverySaveSection(delivery.CaptureSnapshot());
            var restored = JsonUtility.FromJson<CompanionDeliverySaveSection>(JsonUtility.ToJson(data));
            return AgentReportDelivery.Restore(restored.Read(tick), routes, new[] { remote, local });
        }

        private CompanionReportRoutes Routes(bool allowNotice) => new(Scout, Player, "scout-map", "meeting",
            allowNotice, world, world);

        private static AgentReport ScoutReport(string id, long observed)
        {
            var evidence = new AgentEvidence(id, AgentEvidenceKind.ConfirmedSighting, "patrol", Scout,
                Other, Site, 8, StimulusChannel.Sight, .8f, observed, observed + 1800);
            Assert.That(CompanionScoutReport.TryCreate(id, evidence, observed, 3600, out var report), Is.True);
            return report;
        }

        [Test]
        public void DifferentRegionsRequireAKnownProjectionBeforeReportCanBeSent()
        {
            world.CrossRegion = true;
            world.ProjectionReady = false;
            world.Separation = Vector3.up * 500;
            delivery.TryQueue(Route("remote", ScoutReport("report", 0), Player, 0));
            delivery.Step(0);
            Assert.That(delivery.CaptureSnapshot().Pending[0].ReceiveFromTick, Is.Null);
            world.ProjectionReady = true;
            delivery.Step(20);
            delivery.Step(319);
            Assert.That(delivery.TryGetReceipt("report", Player, out _), Is.False);
            delivery.Step(320);
            Assert.That(delivery.TryGetReceipt("report", Player, out _), Is.True);
        }

        [Test]
        public void ReportBudgetDefersOldestAttemptWithoutChangingItsDeadline()
        {
            for (var index = 0; index < 17; index++)
            {
                var id = "report." + index;
                Assert.That(delivery.TryQueue(Route(id, ScoutReport(id, index), Player, 20)), Is.True);
            }
            delivery.Step(20);
            var pending = delivery.CaptureSnapshot().Pending;
            Assert.That(pending[0].Delivery.DeliveryId, Is.EqualTo("report.0"));
            Assert.That(pending[0].ReceiveFromTick, Is.Null);
            Assert.That(pending[0].Delivery.Report.ExpiresTick, Is.EqualTo(3600));
            delivery.Step(21);
            delivery.Step(320);
            Assert.That(delivery.TryGetReceipt("report.16", Player, out _), Is.True);
            Assert.That(delivery.TryGetReceipt("report.0", Player, out _), Is.False);
            delivery.Step(321);
            Assert.That(delivery.TryGetReceipt("report.0", Player, out _), Is.True);
        }

        private static ReportDelivery Route(string id, in AgentReport report, AgentId recipient, long queued,
            string channel = "scout-map") => new(id, report, channel, Scout, recipient, queued, null);
    }
}
