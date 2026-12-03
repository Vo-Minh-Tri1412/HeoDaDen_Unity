using System;
using System.Collections.Generic;
using System.Linq;

namespace MochiGrove.Agents.Runtime.Companions
{
    [Serializable]
    public sealed class CompanionDeliverySave
    {
        public string id, report, channel, sender, recipient;
        public long queued, receiveFrom, received;
        public string[] relay;

        internal CompanionDeliverySave(in ReportDelivery delivery, long? readyAt, long? receivedAt)
        {
            id = delivery.DeliveryId;
            report = delivery.Report.ReportId;
            channel = delivery.ChannelId;
            sender = delivery.Sender.Value;
            recipient = delivery.Recipient.Value;
            queued = delivery.QueuedTick;
            receiveFrom = readyAt ?? -1;
            received = receivedAt ?? -1;
            relay = delivery.RelayChain?.Select(actor => actor.Value).ToArray() ?? Array.Empty<string>();
        }

        internal ReportDelivery Read(IReadOnlyDictionary<string, AgentReport> reports)
        {
            if (report == null || !reports.TryGetValue(report, out var payload) || relay == null)
                throw new ArgumentException("Missing companion delivery payload.");
            return new ReportDelivery(id, payload, channel, new AgentId(sender), new AgentId(recipient),
                queued, Array.ConvertAll(relay, actor => new AgentId(actor)));
        }
    }
}
