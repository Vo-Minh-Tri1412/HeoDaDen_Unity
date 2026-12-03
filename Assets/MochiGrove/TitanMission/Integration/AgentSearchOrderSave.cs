using System;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal struct AgentSearchOrderSave
    {
        public string id, incident, node, unit, trigger, region;
        public Vector3 position;
        public float uncertainty;
        public long triggered, decided, deployed;

        internal AgentSearchOrderSave(SearchOrder value)
        {
            id = value.OrderId;
            incident = value.IncidentId;
            node = value.CommandNodeId;
            unit = value.UnitId;
            trigger = value.TriggerId;
            region = value.BelievedArea.RegionId;
            position = value.BelievedArea.Position;
            uncertainty = value.UncertaintyMeters;
            triggered = value.TriggerTick;
            decided = value.DecisionTick;
            deployed = value.DeployTick;
        }

        internal SearchOrder ToOrder() => new(id, incident, node, string.IsNullOrEmpty(unit) ? null : unit, trigger,
            new AgentWorldPoint(region, position), uncertainty, triggered, decided, deployed);
    }
}
