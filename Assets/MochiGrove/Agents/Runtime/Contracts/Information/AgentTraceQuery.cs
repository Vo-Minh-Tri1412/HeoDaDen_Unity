namespace MochiGrove.Agents.Runtime
{
    public readonly struct AgentTraceQuery
    {
        public AgentWorldPoint Center { get; }
        public float RadiusMeters { get; }
        public StimulusChannel Channels { get; }
        public long Tick { get; }
        public int Limit { get; }

        public AgentTraceQuery(AgentWorldPoint center, float radiusMeters, StimulusChannel channels, long tick,
            int limit)
        {
            Center = center;
            RadiusMeters = radiusMeters;
            Channels = channels;
            Tick = tick;
            Limit = limit;
        }
    }
}
