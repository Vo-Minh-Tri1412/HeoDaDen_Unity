using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public sealed class SearchRoutineSnapshot
    {
        public const int CurrentVersion = 1;
        public int Version { get; }
        public long LastStep { get; }
        public long LastInput { get; }
        public long NextToken { get; }
        public IReadOnlyList<SearchIncidentSnapshot> Incidents { get; }
        public IReadOnlyList<SearchClaim> Claims { get; }
        public IReadOnlyList<(AgentId Actor, string EventId)> Accepted { get; }

        public SearchRoutineSnapshot(int version, long lastStep, long lastInput, long nextToken,
            IReadOnlyList<SearchIncidentSnapshot> incidents, IReadOnlyList<SearchClaim> claims,
            IReadOnlyList<(AgentId Actor, string EventId)> accepted)
        {
            (Version, LastStep, LastInput, NextToken) = (version, lastStep, lastInput, nextToken);
            Incidents = AppraisalReadings.Copy(incidents);
            Claims = AppraisalReadings.Copy(claims);
            Accepted = AppraisalReadings.Copy(accepted);
        }
    }
}
