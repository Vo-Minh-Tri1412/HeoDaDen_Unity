namespace MochiGrove.Agents.Runtime
{
    // The host resolves this from command and layout data, independently of navigation readiness.
    public readonly struct RoutineCheckInAssignment
    {
        public string UnitId { get; }
        public string NodeId { get; }
        public AgentId Receiver { get; }
        public AgentWorldPoint AssignedArea { get; }

        public RoutineCheckInAssignment(string unitId, string nodeId, AgentId receiver, AgentWorldPoint assignedArea)
        {
            UnitId = unitId;
            NodeId = nodeId;
            Receiver = receiver;
            AssignedArea = assignedArea;
        }
    }
}
