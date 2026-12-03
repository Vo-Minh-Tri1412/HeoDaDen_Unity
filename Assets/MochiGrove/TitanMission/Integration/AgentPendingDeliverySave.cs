using System;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal struct AgentPendingDeliverySave
    {
        public AgentDeliverySave delivery;
        public long receiveFrom;
        public Vector3 position;

        internal AgentPendingDeliverySave(ReportTransit value)
        {
            delivery = new AgentDeliverySave(value.Delivery);
            receiveFrom = value.ReceiveFromTick ?? -1;
            position = default;
        }

        internal ReportTransit ToTransit() => new(delivery.ToDelivery(), receiveFrom == -1 ? null : receiveFrom);
    }
}
