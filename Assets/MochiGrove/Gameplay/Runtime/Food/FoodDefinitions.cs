using System;
using System.Collections.Generic;

namespace MochiGrove.Gameplay.Runtime.Food
{
    public sealed class FoodDefinitions
    {
        internal readonly Dictionary<string, FoodDefinition> Portions = new(StringComparer.Ordinal);
        internal readonly Dictionary<string, HarvestDefinition> Harvests = new(StringComparer.Ordinal);
        internal readonly Dictionary<string, FoodDiet> Diets = new(StringComparer.Ordinal);
        public int OfferTicks { get; }
        public int TraceRefreshTicks { get; }

        public FoodDefinitions(IEnumerable<FoodDefinition> portions, IEnumerable<HarvestDefinition> harvests,
            IEnumerable<FoodDiet> diets, int offerTicks, int traceRefreshTicks)
        {
            if (offerTicks <= 0 || traceRefreshTicks <= 0) throw new ArgumentOutOfRangeException(nameof(offerTicks));
            (OfferTicks, TraceRefreshTicks) = (offerTicks, traceRefreshTicks);
            foreach (var portion in portions) Portions.Add(portion.Id, portion);
            foreach (var diet in diets) Diets.Add(diet.Id, diet);
            foreach (var harvest in harvests)
            {
                Harvests.Add(harvest.Id, harvest);
                foreach (var row in harvest.Rows)
                {
                    if (row.FeedDietId != null && !Diets.ContainsKey(row.FeedDietId))
                        throw new ArgumentException("Unknown carcass diet: " + row.FeedDietId);
                    foreach (var id in row.OutputDefinitionIds)
                        if (!Portions.ContainsKey(id)) throw new ArgumentException("Unknown food output: " + id);
                }
            }
        }
    }
}
