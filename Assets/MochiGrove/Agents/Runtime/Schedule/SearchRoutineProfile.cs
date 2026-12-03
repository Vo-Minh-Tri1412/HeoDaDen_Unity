using System;

namespace MochiGrove.Agents.Runtime
{
    public sealed class SearchRoutineProfile
    {
        public int DurationTicks { get; }
        public int ClaimTicks { get; }
        public int MaxSearchers { get; }
        public int MinimumPostStaff { get; }
        public int SitesPerSector { get; }
        public float ExpansionMetersPerSecond { get; }
        public float MaximumRadiusMeters { get; }
        public float MinimumConfidence { get; }

        public SearchRoutineProfile(int durationTicks, int claimTicks, int maxSearchers, int minimumPostStaff,
            int sitesPerSector, float expansionMetersPerSecond, float maximumRadiusMeters, float minimumConfidence)
        {
            if (durationTicks <= 0 || claimTicks <= 0 || maxSearchers < 0 || minimumPostStaff < 0 ||
                sitesPerSector < 0 || !float.IsFinite(expansionMetersPerSecond) || expansionMetersPerSecond < 0 ||
                !float.IsFinite(maximumRadiusMeters) || maximumRadiusMeters < 0 ||
                !AppraisalReadings.Is01(minimumConfidence))
                throw new ArgumentException("Invalid search routine tuning.");
            (DurationTicks, ClaimTicks, MaxSearchers, MinimumPostStaff, SitesPerSector,
                ExpansionMetersPerSecond, MaximumRadiusMeters, MinimumConfidence) =
                (durationTicks, claimTicks, maxSearchers, minimumPostStaff, sitesPerSector,
                    expansionMetersPerSecond, maximumRadiusMeters, minimumConfidence);
        }
    }
}
