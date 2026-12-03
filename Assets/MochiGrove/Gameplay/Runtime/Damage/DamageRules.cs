using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Damage
{
    public static class DamageRules
    {
        public const float DefenseFactor = .08f;

        public static float Mitigate(float damage, float defense, DamageMitigation policy) => policy switch
        {
            DamageMitigation.Unarmored => damage,
            DamageMitigation.Proportional => damage / (1 + defense * DefenseFactor),
            DamageMitigation.SandboxFlat => Mathf.Max(1, damage - defense),
            _ => throw new ArgumentOutOfRangeException(nameof(policy))
        };

        /// <summary>Resolves a contact already accepted by the receiver. The receiver commits the health change.</summary>
        public static float Resolve(float damage, float health, float defense = 0, DamageMitigation policy = DamageMitigation.Unarmored)
        {
            float adjusted = Mitigate(damage, defense, policy);
            if (!float.IsFinite(adjusted) || adjusted < 0) throw new InvalidOperationException("Invalid damage mitigation.");
            return Mathf.Min(health, adjusted);
        }
    }
}
