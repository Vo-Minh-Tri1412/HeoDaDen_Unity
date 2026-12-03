using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public sealed class StealthAppraisalSnapshot
    {
        public const int CurrentVersion = 1;
        public int Version { get; }
        public long Tick { get; }
        public IReadOnlyList<AppraisalEpisodeSnapshot> Episodes { get; }
        public IReadOnlyList<(AgentId Recipient, AgentEvidence Evidence, long KnownTick)> Accepted { get; }
        public IReadOnlyList<EncounterMemoryRecord> Encounters { get; }

        public StealthAppraisalSnapshot(int version, long tick, IReadOnlyList<AppraisalEpisodeSnapshot> episodes,
            IReadOnlyList<(AgentId Recipient, AgentEvidence Evidence, long KnownTick)> accepted,
            IReadOnlyList<EncounterMemoryRecord> encounters)
        {
            Version = version;
            Tick = tick;
            Episodes = AppraisalReadings.Copy(episodes);
            Accepted = AppraisalReadings.Copy(accepted);
            Encounters = AppraisalReadings.Copy(encounters);
        }
    }
}
