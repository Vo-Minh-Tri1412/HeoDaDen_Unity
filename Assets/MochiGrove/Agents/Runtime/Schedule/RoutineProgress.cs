namespace MochiGrove.Agents.Runtime
{
    public readonly struct RoutineProgress
    {
        public AgentId Actor { get; }
        public string RoutineId { get; }
        public RoutineTime? LastTime { get; }
        public RoutineActivity? Activity { get; }
        public int WaypointIndex { get; }
        public int DwellRemaining { get; }
        public long? DwellStartedTick { get; }
        public string InterruptionId { get; }
        public bool ResumePending { get; }

        public RoutineProgress(AgentId actor, string routineId, RoutineTime? lastTime, RoutineActivity? activity,
            int waypointIndex, int dwellRemaining, long? dwellStartedTick, string interruptionId, bool resumePending)
        {
            Actor = actor;
            RoutineId = routineId;
            LastTime = lastTime;
            Activity = activity;
            WaypointIndex = waypointIndex;
            DwellRemaining = dwellRemaining;
            DwellStartedTick = dwellStartedTick;
            InterruptionId = interruptionId;
            ResumePending = resumePending;
        }
    }
}
