using System;
using System.Collections.Generic;

namespace MochiGrove.Gameplay.Runtime.Food
{
    public sealed class CutRow
    {
        public int Ordinal { get; }
        public int DurationTicks { get; }
        public double ReachMetres { get; }
        public string CapabilityId { get; }
        public string ToolTag { get; }
        public int RequiredHands { get; }
        public string FeedDietId { get; }
        public float FeedSatiety { get; }
        public IReadOnlyList<string> OutputDefinitionIds { get; }

        public CutRow(int ordinal, int durationTicks, double reachMetres, string capabilityId, string toolTag,
            int requiredHands, string feedDietId, float feedSatiety, params string[] outputDefinitionIds)
        {
            if (ordinal < 0 || durationTicks <= 0 || !double.IsFinite(reachMetres) || reachMetres <= 0 ||
                requiredHands <= 0 || !float.IsFinite(feedSatiety) || feedSatiety < 0 ||
                outputDefinitionIds == null || outputDefinitionIds.Length is < 1 or > 8)
                throw new ArgumentException("Invalid cut row.");
            (Ordinal, DurationTicks, ReachMetres, RequiredHands, FeedDietId, FeedSatiety) =
                (ordinal, durationTicks, reachMetres, requiredHands, feedDietId, feedSatiety);
            CapabilityId = FoodMath.Id(capabilityId, nameof(capabilityId));
            ToolTag = FoodMath.Id(toolTag, nameof(toolTag));
            var outputs = (string[])outputDefinitionIds.Clone();
            foreach (string id in outputs) FoodMath.Id(id, nameof(outputDefinitionIds));
            OutputDefinitionIds = Array.AsReadOnly(outputs);
        }
    }
}
