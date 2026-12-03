using MochiGrove.Gameplay.Runtime.Damage;

namespace MochiGrove.PlayerFoundation.Runtime
{
    /// <summary>Compatibility entry for Foundation's default equipment formula.</summary>
    public static class CombatRules
    {
        public const float DefenseFactor = DamageRules.DefenseFactor;
        public static float Mitigate(float damage, float defense) =>
            DamageRules.Mitigate(damage, defense, DamageMitigation.Proportional);
    }
}
