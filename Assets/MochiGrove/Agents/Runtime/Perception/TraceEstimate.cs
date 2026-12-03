namespace MochiGrove.Agents.Runtime
{
    /// <summary>A current region estimate linked to the original immutable observation.</summary>
    public readonly struct TraceEstimate
    {
        public readonly string ObservationId;
        public readonly AgentWorldPoint Location;
        public readonly float UncertaintyMeters, Confidence01;
        public readonly StimulusChannel Channel;
        public readonly long SampleTick, ExpiresTick;

        public TraceEstimate(string observationId, in AgentWorldPoint location, float uncertaintyMeters,
            StimulusChannel channel, float confidence01, long sampleTick, long expiresTick)
        {
            (ObservationId, Location, UncertaintyMeters, Channel, Confidence01, SampleTick, ExpiresTick) =
                (observationId, location, uncertaintyMeters, channel, confidence01, sampleTick, expiresTick);
        }
    }
}
