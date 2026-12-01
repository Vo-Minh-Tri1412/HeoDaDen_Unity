using System;

namespace MochiGrove.Gameplay.Runtime.Damage
{
    public readonly struct DamageResult
    {
        public float AppliedDamage { get; }
        public float RemainingHealth { get; }
        public bool Applied => AppliedDamage > 0;
        public bool Evaded { get; }
        public DamageResult(float appliedDamage, float remainingHealth, bool evaded = false)
        {
            if (!float.IsFinite(appliedDamage) || appliedDamage < 0 || !float.IsFinite(remainingHealth) || remainingHealth < 0 ||
                evaded && appliedDamage > 0)
                throw new ArgumentException("Invalid damage result.");
            AppliedDamage = appliedDamage; RemainingHealth = remainingHealth; Evaded = evaded;
        }
    }
}
