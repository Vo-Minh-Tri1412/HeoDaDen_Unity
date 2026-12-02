using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct ReportDelivery
    {
        public string DeliveryId { get; }
        public AgentReport Report { get; }
        public string ChannelId { get; }
        public AgentId Sender { get; }
        public AgentId Recipient { get; }
        public long QueuedTick { get; }
        public IReadOnlyList<AgentId> RelayChain { get; }

        public ReportDelivery(string deliveryId, AgentReport report, string channelId, AgentId sender,
            AgentId recipient, long queuedTick, IReadOnlyList<AgentId> relayChain)
        {
            DeliveryId = deliveryId;
            Report = report;
            ChannelId = channelId;
            Sender = sender;
            Recipient = recipient;
            QueuedTick = queuedTick;
            RelayChain = relayChain;
        }
    }
}
