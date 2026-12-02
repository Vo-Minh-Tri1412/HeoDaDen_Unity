namespace MochiGrove.Agents.Runtime
{
    public readonly struct SearchOrder
    {
        public string OrderId { get; }
        public string IncidentId { get; }
        public string CommandNodeId { get; }
        public string UnitId { get; }
        public string TriggerId { get; }
        public AgentWorldPoint BelievedArea { get; }
        public float UncertaintyMeters { get; }
        public long TriggerTick { get; }
        public long DecisionTick { get; }
        public long DeployTick { get; }

        public SearchOrder(string orderId, string incidentId, string commandNodeId, string unitId, string triggerId,
            AgentWorldPoint believedArea, float uncertaintyMeters, long triggerTick, long decisionTick,
            long deployTick)
        {
            OrderId = orderId;
            IncidentId = incidentId;
            CommandNodeId = commandNodeId;
            UnitId = unitId;
            TriggerId = triggerId;
            BelievedArea = believedArea;
            UncertaintyMeters = uncertaintyMeters;
            TriggerTick = triggerTick;
            DecisionTick = decisionTick;
            DeployTick = deployTick;
        }
    }
}
