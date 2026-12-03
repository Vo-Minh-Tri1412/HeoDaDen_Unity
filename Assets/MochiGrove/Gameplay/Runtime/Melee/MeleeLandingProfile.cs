using System;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    public sealed class MeleeLandingProfile
    {
        public string Id { get; }
        public MeleeImpactProfile Impact { get; }
        public float SafeSpeed { get; }
        public float HpFactor { get; }
        public float ImpactFactor { get; }

        public MeleeLandingProfile(string id, MeleeImpactProfile impact, float safeSpeed, float hpFactor, float impactFactor)
        {
            if (string.IsNullOrWhiteSpace(id) || impact == null || impact.SubdualEffectId != null ||
                !MeleeRules.Nonnegative(safeSpeed) || !MeleeRules.Nonnegative(hpFactor) ||
                !MeleeRules.Nonnegative(impactFactor))
                throw new ArgumentException("Invalid Melee landing definition.");
            (Id, Impact, SafeSpeed, HpFactor, ImpactFactor) = (id, impact, safeSpeed, hpFactor, impactFactor);
        }
    }
}
