namespace MochiGrove.Agents.Runtime.EggCondition
{
    public sealed class EggConditionSection
    {
        public int Version { get; }
        public EggConditionState[] States { get; }
        public EggImpactReceipt[] Receipts { get; }

        public EggConditionSection(int version, EggConditionState[] states, EggImpactReceipt[] receipts) =>
            (Version, States, Receipts) = (version, states, receipts);
    }
}
