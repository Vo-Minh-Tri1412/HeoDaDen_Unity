namespace MochiGrove.PlayerFoundation.Runtime
{
    /// <summary>Single owner of damage mitigation from equipment defense.</summary>
    public static class CombatRules
    {
        public const float DefenseFactor = .08f;
        public static float Mitigate(float damage, float defense) => damage / (1 + defense * DefenseFactor);
    }
}
