namespace MochiGrove.Agents.Runtime
{
    /// <summary>PhysicalActions publishes the committed verb outcome for MissionFlow, Information, and presentation.</summary>
    public readonly struct PhysicalActionOutcome
    {
        public PhysicalActionEffect Effect { get; }
        public PhysicalActorCondition? TargetCondition { get; }
        public BodyEvidence? Body { get; }
        public PhysicalReleaseCause ReleaseCause { get; }

        public PhysicalActionOutcome(PhysicalActionEffect effect, PhysicalActorCondition? targetCondition,
            BodyEvidence? body)
            : this(effect, targetCondition, body, PhysicalReleaseCause.None)
        {
        }

        public PhysicalActionOutcome(PhysicalActionEffect effect, PhysicalActorCondition? targetCondition,
            BodyEvidence? body, PhysicalReleaseCause releaseCause)
        {
            Effect = effect;
            TargetCondition = targetCondition;
            Body = body;
            ReleaseCause = releaseCause;
        }
    }
}
