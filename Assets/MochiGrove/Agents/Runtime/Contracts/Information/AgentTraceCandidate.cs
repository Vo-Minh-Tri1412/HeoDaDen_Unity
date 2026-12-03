namespace MochiGrove.Agents.Runtime
{
    /// <summary>Information supplies a spatial trace candidate for Perception to qualify.</summary>
    public readonly struct AgentTraceCandidate
    {
        public readonly AgentTrace Trace;
        public readonly float DistanceMeters, EffectiveRangeMeters;
        public AgentTraceCandidate(in AgentTrace trace, float distanceMeters, float effectiveRangeMeters) =>
            (Trace, DistanceMeters, EffectiveRangeMeters) = (trace, distanceMeters, effectiveRangeMeters);
    }
}
