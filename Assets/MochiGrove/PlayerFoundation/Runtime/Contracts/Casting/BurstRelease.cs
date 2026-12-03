namespace MochiGrove.PlayerFoundation.Runtime
{
    /// <summary>Magic publishes the committed Burst for presentation, Information, and Companion.</summary>
    public readonly struct BurstRelease
    {
        public readonly BurstPlan Plan;
        public float PaidMana => Plan.CostMana;
        public BurstRelease(in BurstPlan plan) => Plan = plan;
    }
}
