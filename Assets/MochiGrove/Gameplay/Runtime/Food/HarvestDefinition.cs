using System;
using System.Collections.Generic;

namespace MochiGrove.Gameplay.Runtime.Food
{
    public sealed class HarvestDefinition
    {
        public string Id { get; }
        public double InitialFreshness { get; }
        public FoodRate FreshnessLoss { get; }
        public FoodTraceSpec Scent { get; }
        public FoodTraceSpec Blood { get; }
        public FoodTraceSpec CutSound { get; }
        public IReadOnlyList<CutRow> Rows { get; }

        public HarvestDefinition(string id, double initialFreshness, FoodRate freshnessLoss, FoodTraceSpec scent,
            FoodTraceSpec blood, FoodTraceSpec cutSound, params CutRow[] rows)
        {
            Id = FoodMath.Id(id, nameof(id));
            if (!FoodMath.Unit(initialFreshness) || rows == null || rows.Length == 0)
                throw new ArgumentException("Invalid harvest definition.");
            FreshnessLoss = freshnessLoss ?? throw new ArgumentNullException(nameof(freshnessLoss));
            (InitialFreshness, Scent, Blood, CutSound) = (initialFreshness, scent, blood, cutSound);
            var copy = (CutRow[])rows.Clone();
            var ordinals = new HashSet<int>();
            foreach (var row in copy)
                if (row == null || !ordinals.Add(row.Ordinal)) throw new ArgumentException("Duplicate or missing cut row.");
            Rows = Array.AsReadOnly(copy);
        }
    }
}
