using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct AppraisalEpisodeSnapshot
    {
        public readonly AgentId Observer;
        public readonly string TrackId, ProfileId;
        public readonly long LastTick, BasisExpires;
        public readonly IReadOnlyList<AppraisalRuleEpisode> Rules;

        public AppraisalEpisodeSnapshot(AgentId observer, string trackId, string profileId, long lastTick,
            long basisExpires, IReadOnlyList<AppraisalRuleEpisode> rules)
        {
            (Observer, TrackId, ProfileId, LastTick, BasisExpires) = (observer, trackId, profileId, lastTick, basisExpires);
            Rules = AppraisalReadings.Copy(rules);
        }
    }
}
