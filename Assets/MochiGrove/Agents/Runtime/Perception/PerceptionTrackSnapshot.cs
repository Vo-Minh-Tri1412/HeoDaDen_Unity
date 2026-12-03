using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct PerceptionTrackSnapshot
    {
        public readonly SubjectRef Observer, Subject;
        public readonly AgentId ObserverId;
        public readonly string TrackId;
        public readonly long Tick, SampleTick, ExpiresTick, LostTick, DwellTicks;
        public readonly double Detection;
        public readonly float Quality, UncertaintyMeters;
        public readonly AgentWorldPoint? LastSeen;
        public readonly bool Attentive, PublishedSight, PublishedIdentity;

        public PerceptionTrackSnapshot(in SubjectRef observer, in SubjectRef subject, AgentId observerId,
            string trackId, long tick, long sampleTick, long expiresTick, long lostTick, long dwellTicks,
            double detection, float quality, float uncertaintyMeters, AgentWorldPoint? lastSeen,
            bool attentive, bool publishedSight, bool publishedIdentity)
        {
            (Observer, Subject, ObserverId, TrackId) = (observer, subject, observerId, trackId);
            (Tick, SampleTick, ExpiresTick, LostTick, DwellTicks) = (tick, sampleTick, expiresTick, lostTick, dwellTicks);
            (Detection, Quality, UncertaintyMeters, LastSeen) = (detection, quality, uncertaintyMeters, lastSeen);
            (Attentive, PublishedSight, PublishedIdentity) = (attentive, publishedSight, publishedIdentity);
        }
    }
}
