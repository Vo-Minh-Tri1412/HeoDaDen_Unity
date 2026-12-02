using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode
{
    public sealed class EncounterMemoryTests
    {
        private static readonly AgentId Witness = new("witness");
        private static readonly AgentId Relay = new("relay");
        private static readonly AgentId Recipient = new("recipient");
        private static readonly AgentId Other = new("other");
        private static readonly AgentWorldPoint Location = new("area", Vector3.one);

        [Test]
        public void ReceiptAddsAnAttributedEncounterOnlyForTheRecipientAndOnlyAfterDelivery()
        {
            IEncounterMemory memory = new EncounterMemory();
            var encounter = Encounter("seen-1", Witness, new[] { "coat-mark" });
            var receipt = Receipt("delivery-1", "report-1", Recipient, encounter);
            Assert.That(memory.AcceptReport(receipt), Is.True);

            var active = new List<AgentEncounter>();
            memory.Collect(Recipient, 9, active);
            memory.Collect(Witness, 10, active);
            memory.Collect(Relay, 10, active);
            memory.Collect(Other, 10, active);
            Assert.That(active, Is.Empty);

            memory.Collect(Recipient, 10, active);
            Assert.That(active.Count, Is.EqualTo(1));
            Assert.That(active[0].Observer, Is.EqualTo(Witness));
            Assert.That(active[0].ObservedTick, Is.EqualTo(5));
            Assert.That(active[0].Location.Position, Is.EqualTo(Location.Position));
            Assert.That(active[0].Confidence01, Is.EqualTo(.65f));

            active.Clear();
            memory.Collect(Recipient, encounter.ExpiresTick, active);
            Assert.That(active, Is.Empty);
        }

        [Test]
        public void SameDeliveryAndRewordedRelayOfSameObservationCannotPadRecipientMemory()
        {
            IEncounterMemory memory = new EncounterMemory();
            var original = Encounter("seen-1", Witness, new[] { "coat-mark" });
            var receipt = Receipt("delivery-1", "report-1", Recipient, original);
            Assert.That(memory.AcceptReport(receipt), Is.True);
            Assert.That(memory.AcceptReport(receipt), Is.False);

            var reworded = Encounter("seen-1", Witness, new[] { "changed-description" });
            Assert.That(memory.AcceptReport(Receipt("delivery-2", "report-2", Recipient, reworded)), Is.False);
            var unrelated = Encounter("seen-2", Witness, new[] { "pack-shape" });
            Assert.That(memory.AcceptReport(Receipt("delivery-1", "report-3", Recipient, unrelated)), Is.False);
            Assert.That(memory.AcceptReport(Receipt("delivery-3", "report-1", Other, original)), Is.True);

            var active = new List<AgentEncounter>();
            memory.Collect(Recipient, 12, active);
            Assert.That(active.Count, Is.EqualTo(1));
            Assert.That(active[0].DescriptionTags, Is.EqualTo(new[] { "coat-mark" }));
        }

        [Test]
        public void HistoricalRecordsRetainStablePayloadsAndCanRebuildDeduplication()
        {
            var memory = new EncounterMemory();
            var tags = new[] { "coat-mark" };
            var chain = new[] { Witness };
            var encounter = Encounter("seen-1", Witness, tags);
            Assert.That(memory.RecordFirsthand(encounter), Is.True);
            Assert.That(memory.RecordFirsthand(encounter), Is.False);
            Assert.That(memory.AcceptReport(Receipt("delivery-1", "report-1", Recipient, encounter, chain)), Is.True);
            tags[0] = "changed";
            chain[0] = Other;

            var records = new List<EncounterMemoryRecord>();
            memory.CollectRecords(Witness, records);
            memory.CollectRecords(Recipient, records);
            Assert.That(records.Count, Is.EqualTo(2));
            Assert.That(records[0].Receipt.HasValue, Is.False);
            Assert.That(records[0].Holder, Is.EqualTo(Witness));
            Assert.That(records[0].Encounter.DescriptionTags, Is.EqualTo(new[] { "coat-mark" }));
            Assert.That(records[1].Holder, Is.EqualTo(Recipient));
            var receipt = records[1].Receipt.Value;
            Assert.That(receipt.ReceivedTick, Is.EqualTo(10));
            Assert.That(receipt.Delivery.RelayChain, Is.EqualTo(new[] { Witness }));
            Assert.That(receipt.Delivery.Report.Encounter.Value.DescriptionTags, Is.EqualTo(new[] { "coat-mark" }));

            IEncounterMemory restored = new EncounterMemory();
            Assert.That(restored.RecordFirsthand(records[0].Encounter), Is.True);
            Assert.That(restored.AcceptReport(receipt), Is.True);
            Assert.That(restored.AcceptReport(receipt), Is.False);
        }

        [Test]
        public void MissingRecipientOrWrongProvenanceLeavesMemoryUnchanged()
        {
            IEncounterMemory memory = new EncounterMemory();
            var encounter = Encounter("seen-1", Witness, new[] { "coat-mark" });
            Assert.That(memory.AcceptReport(Receipt("delivery-1", "report-1", default, encounter)), Is.False);
            var incorrect = new AgentReport("report-2", Other, null, encounter, null, 6, 25);
            var delivery = new ReportDelivery("delivery-2", incorrect, "handoff", Relay, Recipient, 7, null);
            Assert.That(memory.AcceptReport(new ReportReceipt(delivery, 10)), Is.False);
            var valid = Receipt("delivery-2", "report-2", Recipient, encounter);
            Assert.That(memory.AcceptReport(new ReportReceipt(valid.Delivery, 25)), Is.False);
            Assert.That(memory.AcceptReport(valid), Is.True);
        }

        [Test]
        public void AReportCanMatchAProtectedDescriptionWithoutTransferringRecognition()
        {
            var memory = new EncounterMemory();
            var identity = new AgentId("subject");
            var encountered = new AgentEncounter("seen-1", Witness, identity, Location, 5, 20, .65f, new[] { "coat-mark" });
            Assert.That(memory.AcceptReport(Receipt("delivery-1", "report-1", Recipient, encountered)), Is.True);

            var matches = new List<AgentEncounter>();
            memory.CollectMatches(Recipient, 11, 11, default, null, matches);
            memory.CollectMatches(Recipient, 11, 11, new AgentId("different-subject"), new[] { "coat-mark" }, matches);
            memory.CollectMatches(Recipient, 20, 20, identity, new[] { "coat-mark" }, matches);
            Assert.That(matches, Is.Empty);
            memory.CollectMatches(Recipient, 11, 11, default, new[] { "coat-mark" }, matches);
            Assert.That(matches.Count, Is.EqualTo(1));
            Assert.That(matches[0].Observer, Is.EqualTo(Witness));
        }

        private static AgentEncounter Encounter(string id, AgentId observer, string[] tags) =>
            new(id, observer, default, Location, 5, 20, .65f, tags);

        private static ReportReceipt Receipt(string deliveryId, string reportId, AgentId recipient,
            in AgentEncounter encounter, IReadOnlyList<AgentId> chain = null)
        {
            var report = new AgentReport(reportId, encounter.Observer, null, encounter, null, 6, 25);
            var delivery = new ReportDelivery(deliveryId, report, "handoff", Relay, recipient, 7, chain ?? new[] { Witness });
            return new ReportReceipt(delivery, 10);
        }
    }
}
