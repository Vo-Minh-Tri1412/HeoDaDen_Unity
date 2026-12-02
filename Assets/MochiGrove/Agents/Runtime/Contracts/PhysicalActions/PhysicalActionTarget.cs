namespace MochiGrove.Agents.Runtime
{
    public readonly struct PhysicalActionTarget
    {
        public AgentId Actor { get; }
        public string BodyId { get; }

        public PhysicalActionTarget(AgentId actor, string bodyId)
        {
            Actor = actor;
            BodyId = bodyId;
        }
    }
}
