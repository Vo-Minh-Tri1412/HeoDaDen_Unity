namespace MochiGrove.Gameplay.Runtime.Contracts.Abilities
{
    /// <summary>The effect preparation owner measures matter for AbilityBudget pricing.</summary>
    public readonly struct PreparedMatterQuote
    {
        public readonly double ExistingCubicMeters, CreatedCubicMeters;
        public PreparedMatterQuote(double existingCubicMeters, double createdCubicMeters) =>
            (ExistingCubicMeters, CreatedCubicMeters) = (existingCubicMeters, createdCubicMeters);
    }
}
