using MochiGrove.Agents.Runtime;

namespace MochiGrove.Audio.Runtime.Contracts
{
    public readonly struct AcousticSourceRead
    {
        public readonly string OccurrenceId, ProfileId;
        public readonly AgentWorldPoint Point;
        public readonly AgentId Source;
        public readonly float Magnitude, IntrinsicCover01;
        public readonly long Tick;

        public AcousticSourceRead(string occurrenceId, string profileId, AgentWorldPoint point,
            AgentId source, float magnitude, float intrinsicCover01, long tick) =>
            (OccurrenceId, ProfileId, Point, Source, Magnitude, IntrinsicCover01, Tick) =
            (occurrenceId, profileId, point, source, magnitude, intrinsicCover01, tick);
    }
}
