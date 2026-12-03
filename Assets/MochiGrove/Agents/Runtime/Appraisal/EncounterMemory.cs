using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>Personal encounters and attributed reports owned by their explicit recipients.</summary>
    public sealed class EncounterMemory : IEncounterMemory
    {
        private readonly Dictionary<AgentId, List<EncounterMemoryRecord>> records = new();
        private readonly HashSet<(AgentId Holder, AgentId Witness, string EncounterId)> encounters = new();
        private readonly HashSet<(AgentId Holder, string DeliveryId)> deliveries = new();

        public bool RecordFirsthand(in AgentEncounter encounter)
        {
            if (!IsValid(encounter)) return false;
            return TryStore(new EncounterMemoryRecord(encounter.Observer, Copy(encounter), null));
        }

        public bool AcceptReport(in ReportReceipt receipt)
        {
            var delivery = receipt.Delivery;
            var report = delivery.Report;
            if (!delivery.Recipient.IsValid || !delivery.Sender.IsValid ||
                !AppraisalReadings.IsId(delivery.DeliveryId) || !AppraisalReadings.IsId(delivery.ChannelId) ||
                !AppraisalReadings.IsId(report.ReportId) || !report.Encounter.HasValue)
                return false;

            var observed = report.Encounter.Value;
            if (!IsValid(observed) || !report.OriginalObserver.Equals(observed.Observer) ||
                report.CreatedTick < observed.ObservedTick || delivery.QueuedTick < report.CreatedTick ||
                receipt.ReceivedTick < delivery.QueuedTick || receipt.ReceivedTick >= report.ExpiresTick ||
                deliveries.Contains((delivery.Recipient, delivery.DeliveryId)))
                return false;

            var encounter = Copy(observed);
            var savedReport = new AgentReport(report.ReportId, report.OriginalObserver, report.Evidence, encounter,
                report.CheckInId, report.CreatedTick, report.ExpiresTick);
            var savedDelivery = new ReportDelivery(delivery.DeliveryId, savedReport, delivery.ChannelId, delivery.Sender,
                delivery.Recipient, delivery.QueuedTick, AppraisalReadings.Copy(delivery.RelayChain));
            var savedReceipt = new ReportReceipt(savedDelivery, receipt.ReceivedTick);
            return TryStore(new EncounterMemoryRecord(delivery.Recipient, encounter, savedReceipt));
        }

        public void Collect(AgentId observer, long tick, List<AgentEncounter> destination)
        {
            if (!records.TryGetValue(observer, out var history)) return;
            foreach (var record in history)
                if (record.KnownSinceTick <= tick && tick < record.Encounter.ExpiresTick)
                    destination.Add(record.Encounter);
        }

        /// <summary>Appends earlier eligible facts. A description match is evidence of resemblance.</summary>
        public void CollectMatches(AgentId observer, long observedTick, long tick, AgentId recognizedTarget,
            IReadOnlyList<string> descriptionTags, List<AgentEncounter> destination)
        {
            if (!records.TryGetValue(observer, out var history)) return;
            foreach (var record in history)
            {
                var encounter = record.Encounter;
                if (record.KnownSinceTick > tick || tick >= encounter.ExpiresTick ||
                    encounter.ObservedTick >= observedTick)
                    continue;

                if (recognizedTarget.IsValid && encounter.RecognizedTarget.IsValid)
                {
                    if (recognizedTarget.Equals(encounter.RecognizedTarget)) destination.Add(encounter);
                    continue;
                }

                if (encounter.DescriptionTags.Count > 0 &&
                    AppraisalReadings.ContainsAll(descriptionTags, encounter.DescriptionTags))
                    destination.Add(encounter);
            }
        }

        /// <summary>Includes expired records for checkpoints and deduplication. Restore in this order.</summary>
        public void CollectRecords(AgentId observer, List<EncounterMemoryRecord> destination)
        {
            if (records.TryGetValue(observer, out var history)) destination.AddRange(history);
        }

        public void CollectRecords(List<EncounterMemoryRecord> destination)
        {
            var holders = new List<AgentId>(records.Keys);
            holders.Sort((left, right) => StringComparer.Ordinal.Compare(left.Value, right.Value));
            foreach (var holder in holders) CollectRecords(holder, destination);
        }

        private bool TryStore(in EncounterMemoryRecord record)
        {
            var encounter = record.Encounter;
            if (!encounters.Add((record.Holder, encounter.Observer, encounter.EncounterId))) return false;

            if (record.Receipt.HasValue)
                deliveries.Add((record.Holder, record.Receipt.Value.Delivery.DeliveryId));
            if (!records.TryGetValue(record.Holder, out var history))
            {
                history = new List<EncounterMemoryRecord>();
                records.Add(record.Holder, history);
            }
            history.Add(record);
            return true;
        }

        private static bool IsValid(in AgentEncounter encounter)
        {
            if (!AppraisalReadings.IsId(encounter.EncounterId) || !encounter.Observer.IsValid ||
                !AppraisalReadings.IsWorldPoint(encounter.Location) || encounter.ObservedTick < 0 ||
                encounter.ExpiresTick <= encounter.ObservedTick || !AppraisalReadings.Is01(encounter.Confidence01))
                return false;

            var tags = encounter.DescriptionTags;
            int tagCount = tags?.Count ?? 0;
            for (int i = 0; i < tagCount; i++)
                if (!AppraisalReadings.IsId(tags[i])) return false;
            return encounter.RecognizedTarget.IsValid || tagCount > 0;
        }

        private static AgentEncounter Copy(in AgentEncounter encounter) =>
            new(encounter.EncounterId, encounter.Observer, encounter.RecognizedTarget, encounter.Location,
                encounter.ObservedTick, encounter.ExpiresTick, encounter.Confidence01,
                AppraisalReadings.Copy(encounter.DescriptionTags));
    }
}
