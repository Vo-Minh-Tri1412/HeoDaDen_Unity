using System;

namespace MochiGrove.Agents.Runtime.Companions
{
    public sealed class CompanionReportRoutes : ICompanionReportWorld
    {
        private readonly AgentId scout, recipient;
        private readonly string remote, handoff;
        private readonly bool allowRemoteNotices;
        private readonly ICompanionReportEndpoints endpoints;
        private readonly ITraceRegionMap regions;
        private readonly IReportChannelWorld legacy;

        public CompanionReportRoutes(AgentId scout, AgentId recipient, string remote, string handoff,
            bool allowRemoteNotices, ICompanionReportEndpoints endpoints, ITraceRegionMap regions,
            IReportChannelWorld legacy = null)
        {
            if (!scout.IsValid || !recipient.IsValid || scout.Equals(recipient) ||
                !InformationReadings.HasId(remote) || !InformationReadings.HasId(handoff) || remote == handoff)
                throw new ArgumentException("Invalid companion report routes.");
            this.scout = scout;
            this.recipient = recipient;
            this.remote = remote;
            this.handoff = handoff;
            this.allowRemoteNotices = allowRemoteNotices;
            this.endpoints = endpoints ?? throw new ArgumentNullException(nameof(endpoints));
            this.regions = regions ?? throw new ArgumentNullException(nameof(regions));
            this.legacy = legacy;
        }

        public bool IsCompanionChannel(string channelId) => channelId == remote || channelId == handoff;

        public bool AllowsScoutReport(in ReportDelivery delivery) => CorrectPair(delivery);

        public bool AllowsNotice(in ReportDelivery delivery) =>
            CorrectPair(delivery) && (delivery.ChannelId == handoff ||
                (delivery.ChannelId == remote && allowRemoteNotices));

        public bool CanHandoff(in ReportDelivery replacement, long tick) =>
            replacement.ChannelId == handoff && CorrectPair(replacement) &&
            endpoints.CanExchangeLocally(replacement.Sender, replacement.Recipient, tick);

        public bool CanSend(in ReportDelivery delivery, ReportChannel channel, long tick) =>
            IsCompanionChannel(channel.Id) ? IsReachable(delivery, channel, tick) :
                legacy != null && legacy.CanSend(delivery, channel, tick);

        public bool CanReceive(in ReportDelivery delivery, ReportChannel channel, long tick) =>
            IsCompanionChannel(channel.Id) ? IsReachable(delivery, channel, tick) :
                legacy != null && legacy.CanReceive(delivery, channel, tick);

        private bool CorrectPair(in ReportDelivery delivery) =>
            delivery.Sender.Equals(scout) && delivery.Recipient.Equals(recipient) &&
            delivery.Report.OriginalObserver.Equals(scout);

        private bool IsReachable(in ReportDelivery delivery, ReportChannel channel, long tick)
        {
            if (!CorrectPair(delivery) ||
                !endpoints.TryReadPosition(scout, tick, out var origin) || !InformationReadings.HasPoint(origin) ||
                !endpoints.TryReadPosition(recipient, tick, out var destination) || !InformationReadings.HasPoint(destination))
                return false;
            if (origin.RegionId != destination.RegionId)
            {
                if (!regions.TryProject(destination, origin.RegionId, out var projected) ||
                    projected.RegionId != origin.RegionId || !InformationReadings.HasPoint(projected))
                    return false;
                destination = projected;
            }
            var delta = origin.Position - destination.Position;
            var metresSquared = (double)delta.x * delta.x + (double)delta.y * delta.y + (double)delta.z * delta.z;
            return metresSquared <= (double)channel.RangeMeters * channel.RangeMeters &&
                (channel.Id != handoff || CanHandoff(delivery, tick));
        }
    }
}
