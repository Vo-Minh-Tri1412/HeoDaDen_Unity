using System;
using System.Linq;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal struct AgentDeliverySave
    {
        public string id, channel, sender, recipient;
        public AgentReportSave report;
        public string[] relay;
        public long queued;

        internal AgentDeliverySave(ReportDelivery value)
        {
            id = value.DeliveryId;
            channel = value.ChannelId;
            sender = value.Sender.Value;
            recipient = value.Recipient.Value;
            report = new AgentReportSave(value.Report);
            relay = value.RelayChain?.Select(actor => actor.Value).ToArray();
            queued = value.QueuedTick;
        }

        internal ReportDelivery ToDelivery() => new(id, report.ToReport(), channel, new AgentId(sender),
            new AgentId(recipient), queued, Array.ConvertAll(relay ?? Array.Empty<string>(), actor => new AgentId(actor)));
    }
}
