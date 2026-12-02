namespace MochiGrove.Agents.Runtime.Awareness
{
    /// <summary>A directed hit cue after damage is accepted.</summary>
    public readonly struct AwarenessHit
    {
        public AgentId Victim { get; }
        public AgentWorldPoint SourcePosition { get; }
        public long Tick { get; }

        public AwarenessHit(AgentId victim, AgentWorldPoint sourcePosition, long tick)
        {
            Victim = victim;
            SourcePosition = sourcePosition;
            Tick = tick;
        }
    }
}
