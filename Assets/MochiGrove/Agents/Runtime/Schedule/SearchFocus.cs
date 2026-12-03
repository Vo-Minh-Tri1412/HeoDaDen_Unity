using System;
using MochiGrove.Gameplay.Runtime.Timing;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct SearchFocus
    {
        public readonly AgentWorldPoint Center;
        public readonly float UncertaintyMeters, Confidence;
        public readonly long EvidenceTick;
        public readonly string EvidenceId;

        public SearchFocus(in AgentWorldPoint center, float uncertaintyMeters, float confidence,
            long evidenceTick, string evidenceId)
        {
            (Center, UncertaintyMeters, Confidence, EvidenceTick, EvidenceId) =
                (center, uncertaintyMeters, confidence, evidenceTick, evidenceId);
        }

        internal bool IsNewerThan(in SearchFocus other) =>
            EvidenceTick > other.EvidenceTick || EvidenceTick == other.EvidenceTick &&
            (Confidence > other.Confidence || Confidence == other.Confidence &&
                StringComparer.Ordinal.Compare(EvidenceId, other.EvidenceId) < 0);

        internal float Radius(long tick, SearchRoutineProfile profile) =>
            (float)Math.Min(profile.MaximumRadiusMeters, UncertaintyMeters +
                profile.ExpansionMetersPerSecond * (tick - EvidenceTick) * SimulationClock.StepSeconds);
    }
}
