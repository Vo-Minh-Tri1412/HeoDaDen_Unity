namespace MochiGrove.Agents.Runtime
{
    public readonly struct PhysicalActionOutcome
    {
        public PhysicalActionEffect Effect { get; }
        public PhysicalActorCondition? TargetCondition { get; }
        public BodyEvidence? Body { get; }

        public PhysicalActionOutcome(PhysicalActionEffect effect, PhysicalActorCondition? targetCondition,
            BodyEvidence? body)
        {
            Effect = effect;
            TargetCondition = targetCondition;
            Body = body;
        }
    }
}
