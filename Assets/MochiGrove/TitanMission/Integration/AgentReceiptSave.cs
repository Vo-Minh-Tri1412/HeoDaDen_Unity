using System;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal struct AgentReceiptSave
    {
        public AgentDeliverySave delivery;
        public long received;
        public string commandNode;

        internal AgentReceiptSave(ReportReceipt value, string commandNode = null)
        {
            delivery = new AgentDeliverySave(value.Delivery);
            received = value.ReceivedTick;
            this.commandNode = commandNode;
        }

        internal ReportReceipt ToReceipt() => new(delivery.ToDelivery(), received);
    }
}
