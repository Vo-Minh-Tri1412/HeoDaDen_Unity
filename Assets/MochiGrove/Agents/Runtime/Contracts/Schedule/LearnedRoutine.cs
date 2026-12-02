namespace MochiGrove.Agents.Runtime
{
    public readonly struct LearnedRoutine
    {
        public AgentId Learner { get; }
        public AgentId Subject { get; }
        public string RoutineId { get; }
        public string BlockId { get; }
        public AgentId Source { get; }
        public long LearnedTick { get; }

        public LearnedRoutine(AgentId learner, AgentId subject, string routineId, string blockId, AgentId source,
            long learnedTick)
        {
            Learner = learner;
            Subject = subject;
            RoutineId = routineId;
            BlockId = blockId;
            Source = source;
            LearnedTick = learnedTick;
        }
    }
}
