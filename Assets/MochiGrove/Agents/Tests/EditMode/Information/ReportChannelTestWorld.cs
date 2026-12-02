using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.Agents.Tests.EditMode.Information
{
    internal sealed class ReportChannelTestWorld : IReportChannelWorld
    {
        internal Dictionary<AgentId, float> Positions { get; } = new();
        internal bool Interrupted { get; set; }

        public bool CanSend(in ReportDelivery delivery, ReportChannel channel, long tick) =>
            CanReach(delivery, channel);

        public bool CanReceive(in ReportDelivery delivery, ReportChannel channel, long tick) =>
            CanReach(delivery, channel);

        private bool CanReach(in ReportDelivery delivery, ReportChannel channel) =>
            !Interrupted && Positions.TryGetValue(delivery.Sender, out var sender) &&
            Positions.TryGetValue(delivery.Recipient, out var recipient) &&
            Math.Abs(sender - recipient) <= channel.RangeMeters;
    }
}
