using System;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    public sealed class MeleeImpactProfile
    {
        public string Id { get; }
        public MeleeChannel Channel { get; }
        public float Damage { get; }
        public float Impact { get; }
        public bool Parryable { get; }
        public bool CanKnockdown { get; }
        public string TraceId { get; }
        public string SubdualEffectId { get; }
        public float SubdualFloor { get; }
        public float SubdualImpact { get; }
        public float SubdualFailureHp { get; }

        public MeleeImpactProfile(string id, MeleeChannel channel, float damage, float impact,
            bool parryable, bool canKnockdown, string traceId,
            (string effectId, float floor, float threshold, float failureHp) subdual = default)
        {
            if (string.IsNullOrWhiteSpace(id) || (channel != MeleeChannel.Blunt && channel != MeleeChannel.Cut &&
                channel != MeleeChannel.Pierce) || !MeleeRules.Nonnegative(damage) || !MeleeRules.Nonnegative(impact) ||
                !MeleeRules.Nonnegative(subdual.floor) || !MeleeRules.Nonnegative(subdual.threshold) ||
                !MeleeRules.Nonnegative(subdual.failureHp) ||
                (subdual.effectId != null && (string.IsNullOrWhiteSpace(subdual.effectId) || subdual.floor <= 0)))
                throw new ArgumentException("Invalid Melee impact definition.");

            (Id, Channel, Damage, Impact, Parryable, CanKnockdown, TraceId) =
                (id, channel, damage, impact, parryable, canKnockdown, traceId);
            (SubdualEffectId, SubdualFloor, SubdualImpact, SubdualFailureHp) = subdual;
        }
    }
}
