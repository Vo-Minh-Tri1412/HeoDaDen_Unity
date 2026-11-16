using System;

namespace MochiGrove.Gameplay.Runtime.Damage
{
    public readonly struct DamageResult
    {
        public float AppliedDamage { get; }
        public float RemainingHealth { get; }
        public bool Applied => AppliedDamage > 0;
        public DamageResult(float appliedDamage, float remainingHealth)
        {
            if (!float.IsFinite(appliedDamage) || appliedDamage < 0 || !float.IsFinite(remainingHealth) || remainingHealth < 0)
                throw new ArgumentException("Invalid damage result.");
            AppliedDamage = appliedDamage; RemainingHealth = remainingHealth;
        }
    }
}
