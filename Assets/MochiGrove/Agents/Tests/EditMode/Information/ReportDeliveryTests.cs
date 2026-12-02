using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Information
{
    public sealed class ReportDeliveryTests
    {
        private static readonly AgentId Observer = new("observer");
        private static readonly AgentId Relay = new("relay");
        private static readonly AgentId Command = new("command");
        private ReportChannel remote;
        private ReportChannel local;
        private ReportChannelTestWorld world;
        private AgentReportDelivery service;
        private List<ReportReceipt> receipts;

        [SetUp]
        public void SetUp()
        {
            remote = ScriptableObject.CreateInstance<ReportChannel>();
            local = ScriptableObject.CreateInstance<ReportChannel>();
            JsonUtility.FromJsonOverwrite("{\"id\":\"map\",\"rangeMeters\":30,\"delayTicks\":3,\"lifetimeTicks\":10}",
                remote);
            JsonUtility.FromJsonOverwrite("{\"id\":\"handoff\",\"rangeMeters\":2,\"delayTicks\":0,\"lifetimeTicks\":20}",
                local);
            world = new ReportChannelTestWorld();
            world.Positions.Add(Observer, 0);
            world.Positions.Add(Relay, 1);
            world.Positions.Add(Command, 20);
            service = new AgentReportDelivery(world, new[] { remote, local });
            receipts = new List<ReportReceipt>();
            service.Received += receipts.Add;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(remote);
            Object.DestroyImmediate(local);
        }

        [Test]
        public void RemoteDeliveryRetriesRangeAtBothEndsAndMaintainsObservationTime()
        {
            IReportDelivery delivery = service;
            world.Positions[Command] = 40;
            var message = new ReportDelivery("remote", Report(), "map", Observer, Command, 2, null);
            Assert.That(delivery.TryQueue(message), Is.True);
            Assert.That(delivery.TryQueue(message), Is.False);
            delivery.Step(2);
            world.Positions[Command] = 20;
            delivery.Step(3);
            delivery.Step(5);
            Assert.That(receipts, Is.Empty);
            world.Positions[Command] = 40;
            delivery.Step(6);
            Assert.That(receipts, Is.Empty);
            world.Positions[Command] = 20;
            delivery.Step(7);
            delivery.Step(8);

            Assert.That(receipts.Count, Is.EqualTo(1));
            Assert.That(receipts[0].ReceivedTick, Is.EqualTo(7));
            Assert.That(receipts[0].Delivery.Report.Evidence.Value.ObservedTick, Is.EqualTo(1));
            Assert.That(receipts[0].Delivery.Recipient, Is.EqualTo(Command));
            Assert.That(delivery.TryQueue(new ReportDelivery("new-route", Report(), "map", Observer, Command, 8, null)),
                Is.False);
        }

        [Test]
        public void InterruptedDeliveryExpiresAtTheChannelDeadline()
        {
            var message = new ReportDelivery("remote", Report(), "map", Observer, Command, 2, null);
            Assert.That(service.TryQueue(message), Is.True);
            service.Step(2);
            world.Interrupted = true;
            service.Step(5);
            service.Step(11);
            world.Interrupted = false;
            service.Step(12);
            Assert.That(receipts, Is.Empty);
            Assert.That(service.TryCancel("remote"), Is.False);
        }

        [Test]
        public void LostCourierCancelsOnlyUnreceivedMessagesAndCannotReplayDeliveryId()
        {
            var report = Report();
            var carried = new ReportDelivery("carried", report, "handoff", Observer, Command, 2, null);
            Assert.That(service.TryQueue(new ReportDelivery("delivered", report, "handoff", Observer, Relay, 2, null)),
                Is.True);
            Assert.That(service.TryQueue(carried), Is.True);
            service.Step(2);
            Assert.That(service.CancelCourier(Observer), Is.EqualTo(1));
            world.Positions[Command] = 1;
            service.Step(3);

            Assert.That(receipts.Count, Is.EqualTo(1));
            Assert.That(receipts[0].Delivery.DeliveryId, Is.EqualTo("delivered"));
            Assert.That(service.TryQueue(carried), Is.False);
            var forwarded = new ReportDelivery("rescued", report, "handoff", Relay, Command, 4, new[] { Observer });
            Assert.That(service.TryQueue(forwarded), Is.True);
            service.Step(4);
            Assert.That(receipts.Count, Is.EqualTo(2));
            Assert.That(receipts[1].Delivery.Report.OriginalObserver, Is.EqualTo(Observer));
        }

        [Test]
        public void RelayNeedsAnAcceptedPriorHopAndKeepsAnImmutablePayload()
        {
            var tags = new[] { "original-tag" };
            var report = Report(tags);
            var chain = new[] { Observer };
            Assert.That(service.TryQueue(new ReportDelivery("premature", report, "map", Relay, Command, 2, chain)),
                Is.False);
            Assert.That(service.TryQueue(new ReportDelivery("first", report, "handoff", Observer, Relay, 2, null)),
                Is.True);
            tags[0] = "changed";
            service.Step(2);
            var original = receipts[0].Delivery.Report;
            Assert.That(original.Encounter.Value.DescriptionTags[0], Is.EqualTo("original-tag"));
            Assert.That(service.TryQueue(new ReportDelivery("invalid-chain", original, "map", Relay, Command, 3,
                new[] { Command })), Is.False);
            Assert.That(service.TryQueue(new ReportDelivery("changed-report", report, "map", Relay, Command, 3, chain)),
                Is.False);
            Assert.That(service.TryQueue(new ReportDelivery("valid-relay", original, "map", Relay, Command, 3, chain)),
                Is.True);
            chain[0] = Command;
            service.Step(3);
            service.Step(6);

            Assert.That(receipts.Count, Is.EqualTo(2));
            Assert.That(receipts[1].Delivery.RelayChain, Is.EqualTo(new[] { Observer }));
            Assert.That(receipts[1].Delivery.Report.CheckInId, Is.EqualTo("check-in"));
            Assert.That(receipts[1].Delivery.Report.Encounter.Value.EncounterId, Is.EqualTo("encounter"));
        }

        [Test]
        public void RestoreKeepsPendingLatencyAndDoesNotReemitPriorReceipts()
        {
            var report = Report();
            Assert.That(service.TryQueue(new ReportDelivery("first", report, "handoff", Observer, Relay, 2, null)),
                Is.True);
            service.Step(2);
            var remoteHop = new ReportDelivery("second", report, "map", Relay, Command, 3, new[] { Observer });
            Assert.That(service.TryQueue(remoteHop), Is.True);
            service.Step(3);

            var restored = AgentReportDelivery.Restore(service.CaptureSnapshot(), world, new[] { remote, local });
            var newReceipts = new List<ReportReceipt>();
            restored.Received += newReceipts.Add;
            restored.Step(5);
            Assert.That(newReceipts, Is.Empty);
            Assert.That(restored.TryGetReceipt("report", Relay, out var first), Is.True);
            Assert.That(first.ReceivedTick, Is.EqualTo(2));
            restored.Step(6);
            restored.Step(7);
            Assert.That(newReceipts.Count, Is.EqualTo(1));
            Assert.That(newReceipts[0].Delivery.DeliveryId, Is.EqualTo("second"));
            Assert.That(newReceipts[0].ReceivedTick, Is.EqualTo(6));
        }

        private static AgentReport Report(string[] tags = null)
        {
            var site = new AgentWorldPoint("region", Vector3.right);
            var evidence = new AgentEvidence("observation", AgentEvidenceKind.IndirectClue, "clue", Observer,
                default, site, 2, StimulusChannel.Hearing, .8f, 1, 5);
            AgentEncounter? encounter = tags == null ? null :
                new AgentEncounter("encounter", Observer, default, site, 1, 10, .8f, tags);
            return new AgentReport("report", Observer, evidence, encounter, "check-in", 1, 40);
        }
    }
}
