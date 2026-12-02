namespace MochiGrove.Agents.Runtime
{
    public readonly struct RoutineActivity
    {
        public string RoutineId { get; }
        public string BlockId { get; }
        public string ActivityId { get; }
        public long StartsOnWorldDay { get; }
        public long StartedTick { get; }
        public bool IsInterrupted { get; }

        public RoutineActivity(string routineId, string blockId, string activityId, long startsOnWorldDay,
            long startedTick, bool isInterrupted)
        {
            RoutineId = routineId;
            BlockId = blockId;
            ActivityId = activityId;
            StartsOnWorldDay = startsOnWorldDay;
            StartedTick = startedTick;
            IsInterrupted = isInterrupted;
        }
    }
}
