namespace MochiGrove.Agents.Runtime
{
    public readonly struct WildlifeActionRequest
    {
        public AgentId Actor { get; }
        public long Execution { get; }
        public string IntentId { get; }
        public string WorldEffectId { get; }
        public string InteractionRef { get; }
        public long Tick { get; }

        public WildlifeActionRequest(AgentId actor, long execution, string intentId, string worldEffectId,
            string interactionRef, long tick)
        {
            Actor = actor;
            Execution = execution;
            IntentId = intentId;
            WorldEffectId = worldEffectId;
            InteractionRef = interactionRef;
            Tick = tick;
        }
    }
}
