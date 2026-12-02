namespace MochiGrove.Agents.Runtime
{
    public readonly struct RoutineCheckIn
    {
        public string CheckInId { get; }
        public AgentId Actor { get; }
        public string UnitId { get; }
        public string NodeId { get; }
        public string RoutineId { get; }
        public string BlockId { get; }
        public AgentWorldPoint AssignedArea { get; }
        public long DueTick { get; }
        public long MissedTick { get; }

        public RoutineCheckIn(string checkInId, AgentId actor, string unitId, string nodeId, string routineId,
            string blockId, AgentWorldPoint assignedArea, long dueTick, long missedTick)
        {
            CheckInId = checkInId;
            Actor = actor;
            UnitId = unitId;
            NodeId = nodeId;
            RoutineId = routineId;
            BlockId = blockId;
            AssignedArea = assignedArea;
            DueTick = dueTick;
            MissedTick = missedTick;
        }
    }
}
