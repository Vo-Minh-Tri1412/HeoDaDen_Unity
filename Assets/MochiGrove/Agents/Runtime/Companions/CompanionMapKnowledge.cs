using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime.Companions
{
    public sealed class CompanionMapKnowledge
    {
        private readonly AgentId viewer, scout;
        private readonly IReportDelivery delivery;
        private readonly Predicate<string> isMapChannel;
        private readonly Func<string, float> uncertaintyGrowth;
        private readonly Predicate<string> isRumorKind;
        private readonly long staleTicks, historyTicks;
        private readonly HashSet<string> consumed = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ReportReceipt> history = new(StringComparer.Ordinal);
        private readonly Dictionary<(string Kind, string Region, string Track), string> latest = new();

        public CompanionMapKnowledge(AgentId viewer, AgentId scout, IReportDelivery delivery,
            Predicate<string> isMapChannel, Func<string, float> uncertaintyGrowth, long staleTicks, long historyTicks,
            Predicate<string> isRumorKind = null)
        {
            if (!viewer.IsValid || !scout.IsValid || viewer.Equals(scout) || staleTicks <= 0 || historyTicks < staleTicks)
                throw new ArgumentException("Invalid companion map binding.");
            this.viewer = viewer;
            this.scout = scout;
            this.delivery = delivery ?? throw new ArgumentNullException(nameof(delivery));
            this.isMapChannel = isMapChannel ?? throw new ArgumentNullException(nameof(isMapChannel));
            this.uncertaintyGrowth = uncertaintyGrowth ?? throw new ArgumentNullException(nameof(uncertaintyGrowth));
            this.isRumorKind = isRumorKind;
            this.staleTicks = staleTicks;
            this.historyTicks = historyTicks;
        }

        // Rebuild by replaying the committed delivery receipts after restoring Information.
        // The same method consumes live receipts, without trusting the caller's payload.
        public bool TryConsume(in ReportReceipt candidate)
        {
            var route = candidate.Delivery;
            var id = route.Report.ReportId;
            if (!route.Recipient.Equals(viewer) || !InformationReadings.HasId(id) || consumed.Contains(id) ||
                !delivery.TryGetReceipt(id, viewer, out var receipt) ||
                receipt.Delivery.DeliveryId != route.DeliveryId || receipt.ReceivedTick != candidate.ReceivedTick ||
                !receipt.Delivery.Report.OriginalObserver.Equals(scout) || !isMapChannel(receipt.Delivery.ChannelId) ||
                !string.IsNullOrEmpty(receipt.Delivery.Report.CheckInId))
                return false;

            var marker = Project(receipt, receipt.ReceivedTick, out var confidence);
            consumed.Add(id);
            if (history.TryGetValue(marker.ObservationId, out var earlier))
            {
                var original = Project(earlier, earlier.ReceivedTick, out _);
                if (original.ReceivedTick <= marker.ReceivedTick)
                    return false;
            }
            history[marker.ObservationId] = receipt;

            var track = marker.RecognizedSubject.IsValid ? marker.RecognizedSubject.Value : marker.ObservationId;
            if (receipt.Delivery.Report.Notice.HasValue)
                track = scout.Value;
            var region = marker.RecognizedSubject.IsValid || receipt.Delivery.Report.Notice.HasValue
                ? string.Empty : marker.Location.RegionId;
            var key = (marker.KindId, region, track);
            if (!latest.TryGetValue(key, out var previous))
                latest.Add(key, marker.ObservationId);
            else
            {
                var current = Project(history[previous], receipt.ReceivedTick, out var previousConfidence);
                if (marker.ObservedTick > current.ObservedTick ||
                    (marker.ObservedTick == current.ObservedTick && (confidence > previousConfidence ||
                     (confidence == previousConfidence &&
                      StringComparer.Ordinal.Compare(marker.ObservationId, current.ObservationId) < 0))))
                    latest[key] = marker.ObservationId;
            }
            return true;
        }

        public bool TryReadHistory(string observationId, long tick, out CompanionMapMarker marker)
        {
            marker = default;
            if (observationId == null || !history.TryGetValue(observationId, out var receipt) || tick < receipt.ReceivedTick)
                return false;
            marker = Project(receipt, tick, out _);
            return true;
        }

        public void CollectLatest(long tick, List<CompanionMapMarker> destination)
        {
            foreach (var observation in latest.Values)
            {
                if (TryReadHistory(observation, tick, out var marker))
                    destination.Add(marker);
            }
        }

        private CompanionMapMarker Project(in ReportReceipt receipt, long tick, out float confidence)
        {
            var report = receipt.Delivery.Report;
            string observation, kind;
            AgentWorldPoint location;
            AgentId subject;
            long observed;
            float radius;
            if (report.Notice is CompanionNotice notice)
            {
                observation = notice.NoticeId;
                kind = notice.KindId;
                location = notice.SubjectArea;
                observed = notice.ObservedTick;
                radius = notice.RadiusMeters;
                subject = default;
                confidence = 1f;
            }
            else if (report.Evidence is AgentEvidence evidence)
            {
                observation = evidence.ObservationId;
                kind = evidence.EvidenceTypeId;
                location = evidence.Location;
                observed = evidence.ObservedTick;
                radius = evidence.UncertaintyMeters;
                subject = evidence.RecognizedSubject;
                confidence = evidence.Confidence01;
            }
            else
            {
                var encounter = report.Encounter.Value;
                observation = encounter.EncounterId;
                kind = encounter.DescriptionTags != null && encounter.DescriptionTags.Count > 0
                    ? encounter.DescriptionTags[0] : encounter.EncounterId;
                location = encounter.Location;
                observed = encounter.ObservedTick;
                radius = 0;
                subject = encounter.RecognizedTarget;
                confidence = encounter.Confidence01;
            }

            var age = Math.Max(0, tick - observed);
            var speed = uncertaintyGrowth(kind);
            if (!InformationReadings.NonNegative(speed))
                throw new InvalidOperationException("Invalid map uncertainty tuning.");
            radius = (float)Math.Min(float.MaxValue, radius + speed * (age / 60d));
            return new CompanionMapMarker(observation, kind, report.OriginalObserver.Value, subject, location,
                radius, observed, receipt.ReceivedTick, age >= staleTicks, age >= historyTicks,
                isRumorKind != null && isRumorKind(kind));
        }
    }
}
