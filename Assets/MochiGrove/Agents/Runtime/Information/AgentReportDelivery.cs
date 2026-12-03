using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime.Companions;

namespace MochiGrove.Agents.Runtime
{
    public sealed class AgentReportDelivery : IReportDelivery
    {
        private const int CompanionAttemptsPerPair = 16;
        private readonly IReportChannelWorld world;
        private readonly Dictionary<string, ReportChannel> channels = new(StringComparer.Ordinal);
        private readonly Dictionary<string, AgentReport> reports = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ReportTransit> pending = new(StringComparer.Ordinal);
        private readonly Dictionary<(string ReportId, AgentId Recipient), ReportReceipt> received = new();
        private readonly HashSet<(string ReportId, AgentId Recipient)> queuedRecipients = new();
        private readonly HashSet<string> usedDeliveryIds = new(StringComparer.Ordinal);
        private readonly List<string> stepIds = new();
        private readonly Dictionary<(AgentId Sender, AgentId Recipient), int> companionAttempts = new();
        private bool stepping;
        private long steppedThrough = -1;
        private long lastHandoff = -1;

        public event Action<ReportReceipt> Received;

        public AgentReportDelivery(IReportChannelWorld world, IEnumerable<ReportChannel> channels)
        {
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            if (channels == null)
                throw new ArgumentNullException(nameof(channels));
            foreach (var channel in channels)
            {
                if (channel == null || !InformationReadings.HasId(channel.Id) ||
                    !InformationReadings.NonNegative(channel.RangeMeters) || channel.DelayTicks < 0 ||
                    channel.LifetimeTicks <= channel.DelayTicks || !this.channels.TryAdd(channel.Id, channel))
                    throw new ArgumentException("Invalid or duplicate report channel.", nameof(channels));
            }
        }

        public bool TryQueue(in ReportDelivery delivery)
        {
            var report = delivery.Report;
            var recipient = (report.ReportId, delivery.Recipient);
            if (!InformationReadings.HasId(delivery.DeliveryId) || !ValidReport(report) ||
                !delivery.Sender.IsValid || !delivery.Recipient.IsValid || delivery.Sender.Equals(delivery.Recipient) ||
                delivery.QueuedTick < report.CreatedTick || delivery.QueuedTick < steppedThrough ||
                delivery.ChannelId == null || !channels.TryGetValue(delivery.ChannelId, out var channel) ||
                InformationReadings.AddTicks(delivery.QueuedTick, channel.DelayTicks) >= report.ExpiresTick ||
                usedDeliveryIds.Contains(delivery.DeliveryId) || queuedRecipients.Contains(recipient) ||
                received.ContainsKey(recipient) || !ValidRelay(delivery) || !ValidPurpose(delivery))
                return false;

            if (reports.TryGetValue(report.ReportId, out var original))
            {
                if (!SameReport(report, original))
                    return false;
            }
            else
            {
                original = Snapshot(report);
                reports.Add(report.ReportId, original);
            }

            var stable = new ReportDelivery(delivery.DeliveryId, original, delivery.ChannelId, delivery.Sender,
                delivery.Recipient, delivery.QueuedTick, Copy(delivery.RelayChain));
            pending.Add(stable.DeliveryId, new ReportTransit(stable, null));
            usedDeliveryIds.Add(stable.DeliveryId);
            queuedRecipients.Add(recipient);
            return true;
        }

        public bool TryCancel(string deliveryId)
        {
            if (deliveryId == null || !pending.Remove(deliveryId, out var transit))
                return false;

            queuedRecipients.Remove((transit.Delivery.Report.ReportId, transit.Delivery.Recipient));
            return true;
        }

        /// <summary>The host calls this when undelivered reports carried by this sender are lost.</summary>
        public int CancelCourier(AgentId courier)
        {
            var lost = new List<string>();
            foreach (var pair in pending)
            {
                if (pair.Value.Delivery.Sender.Equals(courier))
                    lost.Add(pair.Key);
            }

            foreach (var id in lost)
                TryCancel(id);
            return lost.Count;
        }

        public bool TryGetReceipt(string reportId, AgentId recipient, out ReportReceipt receipt) =>
            received.TryGetValue((reportId, recipient), out receipt);

        public bool TryReplacePending(string pendingDeliveryId, in ReportDelivery replacement, long tick)
        {
            if (pendingDeliveryId == null || !pending.TryGetValue(pendingDeliveryId, out var transit) ||
                world is not ICompanionReportWorld meeting || tick < steppedThrough || replacement.QueuedTick != tick)
                return false;

            var earlier = transit.Delivery;
            if (tick < earlier.QueuedTick || tick >= Deadline(earlier, channels[earlier.ChannelId]) ||
                earlier.Report.ReportId != replacement.Report.ReportId ||
                !earlier.Recipient.Equals(replacement.Recipient) || !earlier.Sender.Equals(replacement.Sender) ||
                !SameReport(earlier.Report, replacement.Report) || !InformationReadings.HasId(replacement.DeliveryId) ||
                usedDeliveryIds.Contains(replacement.DeliveryId) || replacement.ChannelId == null ||
                !channels.TryGetValue(replacement.ChannelId, out var channel) || channel.DelayTicks != 0 ||
                !ValidRelay(replacement) || !ValidPurpose(replacement) ||
                !meeting.CanHandoff(replacement, tick) || !world.CanSend(replacement, channel, tick) ||
                !world.CanReceive(replacement, channel, tick) ||
                !pending.ContainsKey(pendingDeliveryId) || usedDeliveryIds.Contains(replacement.DeliveryId))
                return false;

            var stable = new ReportDelivery(replacement.DeliveryId, earlier.Report, replacement.ChannelId,
                earlier.Sender, earlier.Recipient, tick, Copy(replacement.RelayChain));
            pending.Remove(pendingDeliveryId);
            usedDeliveryIds.Add(stable.DeliveryId);
            queuedRecipients.Remove((earlier.Report.ReportId, earlier.Recipient));
            var receipt = new ReportReceipt(stable, tick);
            received.Add((earlier.Report.ReportId, earlier.Recipient), receipt);
            lastHandoff = Math.Max(lastHandoff, tick);
            Received?.Invoke(receipt);
            return true;
        }

        public ReportDeliverySnapshot CaptureSnapshot()
        {
            if (stepping || lastHandoff > steppedThrough)
                throw new InvalidOperationException("Capture deliveries between simulation steps.");
            return new ReportDeliverySnapshot
            {
                SteppedThrough = steppedThrough,
                Reports = InformationReadings.SortedCopy(reports.Values,
                    (a, b) => StringComparer.Ordinal.Compare(a.ReportId, b.ReportId)),
                Pending = InformationReadings.SortedCopy(pending.Values,
                    (a, b) => StringComparer.Ordinal.Compare(a.Delivery.DeliveryId, b.Delivery.DeliveryId)),
                Receipts = InformationReadings.SortedCopy(received.Values, CompareReceipts),
                UsedDeliveryIds = InformationReadings.SortedCopy(usedDeliveryIds, StringComparer.Ordinal.Compare)
            };
        }

        public static AgentReportDelivery Restore(ReportDeliverySnapshot snapshot, IReportChannelWorld world,
            IEnumerable<ReportChannel> channels)
        {
            if (snapshot == null || snapshot.Version != ReportDeliverySnapshot.CurrentVersion ||
                snapshot.SteppedThrough < -1 || snapshot.Reports == null || snapshot.Pending == null ||
                snapshot.Receipts == null || snapshot.UsedDeliveryIds == null)
                throw new ArgumentException("Invalid delivery snapshot.", nameof(snapshot));
            var service = new AgentReportDelivery(world, channels);

            foreach (var report in snapshot.Reports)
            {
                if (!ValidReport(report) || !service.reports.TryAdd(report.ReportId, Snapshot(report)))
                    throw new ArgumentException("Invalid report in snapshot.", nameof(snapshot));
            }

            foreach (var receipt in InformationReadings.SortedCopy(snapshot.Receipts, CompareReceipts))
            {
                var delivery = receipt.Delivery;
                if (delivery.Report.ReportId == null || !service.reports.ContainsKey(delivery.Report.ReportId) ||
                    !service.TryQueue(delivery))
                    throw new ArgumentException("Invalid received delivery in snapshot.", nameof(snapshot));

                var channel = service.channels[delivery.ChannelId];
                if (receipt.ReceivedTick > snapshot.SteppedThrough ||
                    receipt.ReceivedTick < InformationReadings.AddTicks(delivery.QueuedTick, channel.DelayTicks) ||
                    receipt.ReceivedTick >= Deadline(delivery, channel))
                    throw new ArgumentException("Invalid receipt tick in snapshot.", nameof(snapshot));

                service.CommitReceipt(service.pending[delivery.DeliveryId].Delivery, receipt.ReceivedTick);
            }

            foreach (var transit in snapshot.Pending)
            {
                var delivery = transit.Delivery;
                if (delivery.Report.ReportId == null || !service.reports.ContainsKey(delivery.Report.ReportId) ||
                    !service.TryQueue(delivery))
                    throw new ArgumentException("Invalid pending delivery in snapshot.", nameof(snapshot));

                var channel = service.channels[delivery.ChannelId];
                var deadline = Deadline(delivery, channel);
                if (snapshot.SteppedThrough >= deadline ||
                    (transit.ReceiveFromTick is long arrival &&
                     (arrival < InformationReadings.AddTicks(delivery.QueuedTick, channel.DelayTicks) ||
                      arrival > InformationReadings.AddTicks(snapshot.SteppedThrough, channel.DelayTicks) ||
                      arrival >= deadline)))
                    throw new ArgumentException("Invalid pending delivery tick in snapshot.", nameof(snapshot));
                service.pending[delivery.DeliveryId] = new ReportTransit(
                    service.pending[delivery.DeliveryId].Delivery, transit.ReceiveFromTick);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in snapshot.UsedDeliveryIds)
            {
                if (!InformationReadings.HasId(id) || !ids.Add(id))
                    throw new ArgumentException("Invalid delivery ID in snapshot.", nameof(snapshot));
            }
            if (!service.usedDeliveryIds.IsSubsetOf(ids))
                throw new ArgumentException("Missing delivery ID in snapshot.", nameof(snapshot));
            service.usedDeliveryIds.UnionWith(ids);
            service.steppedThrough = snapshot.SteppedThrough;
            return service;
        }

        public void Step(long tick)
        {
            if (tick < 0 || tick < steppedThrough || stepping)
                return;

            steppedThrough = tick;
            stepping = true;
            try
            {
                stepIds.AddRange(pending.Keys);
                stepIds.Sort(ComparePending);
                foreach (var id in stepIds)
                {
                    if (pending.TryGetValue(id, out var transit))
                    {
                        var delivery = transit.Delivery;
                        if (delivery.QueuedTick > tick)
                            continue;
                        if (tick >= Deadline(delivery, channels[delivery.ChannelId]))
                            TryCancel(id);
                        else if ((!transit.ReceiveFromTick.HasValue || transit.ReceiveFromTick.Value <= tick) &&
                            (!IsCompanion(delivery) || TryCountCompanionAttempt(delivery)))
                            Advance(transit, tick);
                    }
                }
            }
            finally
            {
                stepIds.Clear();
                companionAttempts.Clear();
                stepping = false;
            }
        }

        private bool IsCompanion(in ReportDelivery delivery) =>
            world is ICompanionReportWorld companionWorld && companionWorld.IsCompanionChannel(delivery.ChannelId);

        private bool TryCountCompanionAttempt(in ReportDelivery delivery)
        {
            var key = (delivery.Sender, delivery.Recipient);
            companionAttempts.TryGetValue(key, out var attempts);
            if (attempts >= CompanionAttemptsPerPair)
                return false;
            companionAttempts[key] = attempts + 1;
            return true;
        }

        private int ComparePending(string first, string second)
        {
            var left = pending[first].Delivery;
            var right = pending[second].Delivery;
            var companion = IsCompanion(left);
            var channelOrder = companion.CompareTo(IsCompanion(right));
            if (channelOrder != 0)
                return channelOrder;
            if (companion)
            {
                var byObserved = ObservedTick(right.Report).CompareTo(ObservedTick(left.Report));
                if (byObserved != 0)
                    return byObserved;
            }
            return StringComparer.Ordinal.Compare(first, second);
        }

        private static long ObservedTick(in AgentReport report) =>
            report.Evidence?.ObservedTick ?? report.Encounter?.ObservedTick ?? report.Notice?.ObservedTick ??
            report.CreatedTick;

        private void Advance(in ReportTransit transit, long tick)
        {
            var delivery = transit.Delivery;
            if (delivery.QueuedTick > tick)
                return;

            var channel = channels[delivery.ChannelId];
            var deadline = Deadline(delivery, channel);
            if (tick >= deadline)
            {
                TryCancel(delivery.DeliveryId);
                return;
            }

            var arrival = transit.ReceiveFromTick;
            if (!arrival.HasValue)
            {
                arrival = InformationReadings.AddTicks(tick, channel.DelayTicks);
                if (arrival.Value >= deadline)
                {
                    TryCancel(delivery.DeliveryId);
                    return;
                }
                if (!world.CanSend(delivery, channel, tick) || !pending.ContainsKey(delivery.DeliveryId))
                    return;

                pending[delivery.DeliveryId] = new ReportTransit(delivery, arrival);
            }

            if (tick < arrival.Value || !world.CanReceive(delivery, channel, tick) ||
                !pending.ContainsKey(delivery.DeliveryId))
                return;

            var receipt = CommitReceipt(delivery, tick);
            Received?.Invoke(receipt);
        }

        private ReportReceipt CommitReceipt(in ReportDelivery delivery, long tick)
        {
            var receipt = new ReportReceipt(delivery, tick);
            TryCancel(delivery.DeliveryId);
            received.Add((delivery.Report.ReportId, delivery.Recipient), receipt);
            return receipt;
        }

        internal static ReportReceipt CopyReceipt(in ReportReceipt receipt)
        {
            var delivery = receipt.Delivery;
            var copied = new ReportDelivery(delivery.DeliveryId, Snapshot(delivery.Report), delivery.ChannelId,
                delivery.Sender, delivery.Recipient, delivery.QueuedTick, Copy(delivery.RelayChain));
            return new ReportReceipt(copied, receipt.ReceivedTick);
        }

        private static long Deadline(in ReportDelivery delivery, ReportChannel channel) =>
            Math.Min(delivery.Report.ExpiresTick,
                InformationReadings.AddTicks(delivery.QueuedTick, channel.LifetimeTicks));

        private static int CompareReceipts(ReportReceipt first, ReportReceipt second)
        {
            var tick = first.ReceivedTick.CompareTo(second.ReceivedTick);
            if (tick != 0)
                return tick;
            // A relay may receive and forward at the same tick as its preceding hop.
            var hops = (first.Delivery.RelayChain?.Count ?? 0).CompareTo(second.Delivery.RelayChain?.Count ?? 0);
            return hops != 0 ? hops : StringComparer.Ordinal.Compare(first.Delivery.DeliveryId, second.Delivery.DeliveryId);
        }

        private bool ValidRelay(in ReportDelivery delivery)
        {
            var report = delivery.Report;
            var chain = delivery.RelayChain;
            if (delivery.Sender.Equals(report.OriginalObserver))
                return chain == null || chain.Count == 0;

            if (!received.TryGetValue((report.ReportId, delivery.Sender), out var prior) ||
                delivery.QueuedTick < prior.ReceivedTick || chain == null)
                return false;

            var earlierChain = prior.Delivery.RelayChain;
            if (chain.Count != earlierChain.Count + 1 || !chain[chain.Count - 1].Equals(prior.Delivery.Sender))
                return false;
            for (var i = 0; i < earlierChain.Count; i++)
            {
                if (!chain[i].Equals(earlierChain[i]))
                    return false;
            }

            for (var i = 0; i < chain.Count; i++)
            {
                if (chain[i].Equals(delivery.Recipient))
                    return false;
            }
            return true;
        }

        internal static bool ValidReport(in AgentReport report)
        {
            if (!InformationReadings.HasId(report.ReportId) || !report.OriginalObserver.IsValid ||
                report.CreatedTick < 0 || report.ExpiresTick <= report.CreatedTick ||
                (!report.Evidence.HasValue && !report.Encounter.HasValue && !report.Notice.HasValue &&
                 !InformationReadings.HasId(report.CheckInId)) ||
                (report.CheckInId != null && report.CheckInId.Length > 0 && !InformationReadings.HasId(report.CheckInId)))
                return false;

            if (report.Evidence is AgentEvidence evidence &&
                (!InformationReadings.IsObservation(evidence) || !evidence.Observer.Equals(report.OriginalObserver) ||
                 evidence.ObservedTick > report.CreatedTick))
                return false;

            if (report.Encounter is AgentEncounter encounter &&
                (!InformationReadings.HasId(encounter.EncounterId) || !encounter.Observer.Equals(report.OriginalObserver) ||
                 !InformationReadings.HasPoint(encounter.Location) || !InformationReadings.Normalized(encounter.Confidence01) ||
                 encounter.ObservedTick < 0 || encounter.ObservedTick > report.CreatedTick ||
                 encounter.ExpiresTick <= encounter.ObservedTick ||
                 (encounter.DescriptionTags == null || encounter.DescriptionTags.Count == 0) &&
                 !encounter.RecognizedTarget.IsValid))
                return false;

            if (report.Notice is not CompanionNotice notice)
                return true;

            return !report.Evidence.HasValue && !report.Encounter.HasValue && string.IsNullOrEmpty(report.CheckInId) &&
                InformationReadings.HasId(notice.NoticeId) && InformationReadings.HasId(notice.KindId) &&
                notice.Author.Equals(report.OriginalObserver) && InformationReadings.HasPoint(notice.SubjectArea) &&
                InformationReadings.NonNegative(notice.RadiusMeters) && notice.ObservedTick >= 0 &&
                notice.ObservedTick <= report.CreatedTick;
        }

        private bool ValidPurpose(in ReportDelivery delivery)
        {
            var report = delivery.Report;
            if (report.Notice.HasValue)
                return delivery.Sender.Equals(report.OriginalObserver) &&
                    world is ICompanionReportWorld noticeWorld && noticeWorld.IsCompanionChannel(delivery.ChannelId) &&
                    noticeWorld.AllowsNotice(delivery);
            return world is not ICompanionReportWorld companionWorld ||
                !companionWorld.IsCompanionChannel(delivery.ChannelId) ||
                (string.IsNullOrEmpty(report.CheckInId) && companionWorld.AllowsScoutReport(delivery));
        }

        private static AgentReport Snapshot(in AgentReport report)
        {
            AgentEncounter? encounter = null;
            if (report.Encounter is AgentEncounter value)
                encounter = new AgentEncounter(value.EncounterId, value.Observer, value.RecognizedTarget,
                    value.Location, value.ObservedTick, value.ExpiresTick, value.Confidence01,
                    Copy(value.DescriptionTags));
            return new AgentReport(report.ReportId, report.OriginalObserver, report.Evidence, encounter,
                report.CheckInId, report.CreatedTick, report.ExpiresTick, report.Notice);
        }

        private static IReadOnlyList<T> Copy<T>(IReadOnlyList<T> source)
        {
            if (source == null || source.Count == 0)
                return Array.Empty<T>();
            var items = new T[source.Count];
            for (var i = 0; i < items.Length; i++)
                items[i] = source[i];
            return Array.AsReadOnly(items);
        }

        private static bool SameReport(in AgentReport first, in AgentReport second) =>
            first.OriginalObserver.Equals(second.OriginalObserver) &&
            (first.CheckInId ?? string.Empty) == (second.CheckInId ?? string.Empty) &&
            first.CreatedTick == second.CreatedTick && first.ExpiresTick == second.ExpiresTick &&
            first.Evidence.HasValue == second.Evidence.HasValue &&
            (!first.Evidence.HasValue || InformationReadings.SameObservation(first.Evidence.Value, second.Evidence.Value)) &&
            first.Encounter.HasValue == second.Encounter.HasValue &&
            (!first.Encounter.HasValue || SameEncounter(first.Encounter.Value, second.Encounter.Value)) &&
            (first.Notice is CompanionNotice notice
                ? second.Notice is CompanionNotice other && SameNotice(notice, other)
                : !second.Notice.HasValue);

        private static bool SameNotice(in CompanionNotice first, in CompanionNotice second) =>
            first.NoticeId == second.NoticeId && first.KindId == second.KindId &&
            (first.RequestId ?? string.Empty) == (second.RequestId ?? string.Empty) &&
            (first.ReasonId ?? string.Empty) == (second.ReasonId ?? string.Empty) && first.Author.Equals(second.Author) &&
            InformationReadings.SamePoint(first.SubjectArea, second.SubjectArea) &&
            first.RadiusMeters == second.RadiusMeters && first.ObservedTick == second.ObservedTick;

        private static bool SameEncounter(in AgentEncounter first, in AgentEncounter second)
        {
            if (first.EncounterId != second.EncounterId || !first.Observer.Equals(second.Observer) ||
                !first.RecognizedTarget.Equals(second.RecognizedTarget) ||
                !InformationReadings.SamePoint(first.Location, second.Location) ||
                first.ObservedTick != second.ObservedTick || first.ExpiresTick != second.ExpiresTick ||
                first.Confidence01 != second.Confidence01)
                return false;

            var count = first.DescriptionTags?.Count ?? 0;
            if (count != (second.DescriptionTags?.Count ?? 0))
                return false;
            for (var i = 0; i < count; i++)
            {
                if (first.DescriptionTags[i] != second.DescriptionTags[i])
                    return false;
            }
            return true;
        }
    }
}
