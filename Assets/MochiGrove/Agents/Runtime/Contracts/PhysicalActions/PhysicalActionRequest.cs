namespace MochiGrove.Agents.Runtime
{
    public readonly struct PhysicalActionRequest
    {
        public AgentId Actor { get; }
        public long Execution { get; }
        public PhysicalActionTarget Target { get; }
        public string VerbId { get; }
        public long StartTick { get; }

        public PhysicalActionRequest(AgentId actor, long execution, PhysicalActionTarget target, string verbId,
            long startTick)
        {
            Actor = actor;
            Execution = execution;
            Target = target;
            VerbId = verbId;
            StartTick = startTick;
        }
    }
}
