namespace MochiGrove.Training.Runtime
{
    public readonly struct TrainingResult
    {
        public TrainingEndReason Reason { get; }
        public int MeleeHits { get; }
        public int SpellHits { get; }
        public float Damage { get; }
        public double GameplaySeconds { get; }
        public TrainingResult(TrainingEndReason reason, int melee, int spells, float damage, double seconds)
        { Reason = reason; MeleeHits = melee; SpellHits = spells; Damage = damage; GameplaySeconds = seconds; }
    }
}
