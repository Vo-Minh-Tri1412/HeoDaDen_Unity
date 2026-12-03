namespace MochiGrove.PlayerFoundation.Runtime.Burst
{
    // The owner snapshot maps these fields to explicit checkpoint DTO rows.
    public readonly struct BurstCastRecord
    {
        public readonly BurstPlan Plan;
        public readonly long StartedTick, RecoveryEndTick;
        public readonly float MinimumManaAfterRelease;

        public BurstCastRecord(in BurstPlan plan, long startedTick, long recoveryEndTick, float minimumManaAfterRelease) =>
            (Plan, StartedTick, RecoveryEndTick, MinimumManaAfterRelease) =
            (plan, startedTick, recoveryEndTick, minimumManaAfterRelease);
    }
}
