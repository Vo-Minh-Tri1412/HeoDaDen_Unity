namespace MochiGrove.Agents.Runtime
{
    public readonly struct AgentTrace
    {
        public string TraceId { get; }
        public string KindId { get; }
        public AgentWorldPoint Location { get; }
        public AgentId Source { get; }
        public long CreatedTick { get; }
        public long RefreshedTick { get; }
        public long ExpiresTick { get; }
        public StimulusChannel Channels { get; }
        public float Intensity { get; }
        public float RangeMeters { get; }
        public float Cover01 { get; }

        public AgentTrace(string traceId, string kindId, AgentWorldPoint location, AgentId source, long createdTick,
            long refreshedTick, long expiresTick, StimulusChannel channels, float intensity, float rangeMeters,
            float cover01)
        {
            TraceId = traceId;
            KindId = kindId;
            Location = location;
            Source = source;
            CreatedTick = createdTick;
            RefreshedTick = refreshedTick;
            ExpiresTick = expiresTick;
            Channels = channels;
            Intensity = intensity;
            RangeMeters = rangeMeters;
            Cover01 = cover01;
        }
    }
}
