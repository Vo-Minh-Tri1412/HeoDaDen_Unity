namespace MochiGrove.Agents.Runtime
{
    /// <summary>Perception owns sight leases, detection, and last-seen reads for Appraisal, PhysicalActions, and HUD projection.</summary>
    public readonly struct SightReading
    {
        public readonly SightStatus Status;
        public readonly AgentDetail Detail;
        public readonly float Detection01;
        public readonly long SampleTick, ExpiresTick;
        public readonly AgentWorldPoint? LastSeen;
        public readonly string TrackId;
        public SightReading(SightStatus status, AgentDetail detail, float detection01,
            long sampleTick, long expiresTick, AgentWorldPoint? lastSeen, string trackId) =>
            (Status, Detail, Detection01, SampleTick, ExpiresTick, LastSeen, TrackId) =
            (status, detail, detection01, sampleTick, expiresTick, lastSeen, trackId);
    }
}
