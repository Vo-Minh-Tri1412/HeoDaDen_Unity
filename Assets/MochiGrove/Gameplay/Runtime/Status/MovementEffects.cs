using System;
using System.Collections.Generic;

namespace MochiGrove.Gameplay.Runtime.Status
{
    // Each source can refresh or remove its own effect. The strongest current slow applies.
    public sealed class MovementEffects
    {
        private readonly Dictionary<string, (float multiplier, long until)> effects = new(StringComparer.Ordinal);
        private readonly List<string> expired = new();

        public void Apply(string source, float multiplier, long untilTick)
        {
            if (string.IsNullOrWhiteSpace(source) || !float.IsFinite(multiplier) || multiplier <= 0 || multiplier > 1 || untilTick <= 0)
                throw new ArgumentException("A movement slow requires a source, multiplier and expiry tick.");
            effects[source] = (multiplier, untilTick);
        }

        public void Remove(string source) => effects.Remove(source);

        public float ReadMultiplier(long tick)
        {
            float multiplier = 1;
            foreach (var entry in effects)
            {
                if (entry.Value.until <= tick) expired.Add(entry.Key);
                else multiplier = Math.Min(multiplier, entry.Value.multiplier);
            }
            foreach (var id in expired) effects.Remove(id);
            expired.Clear();
            return multiplier;
        }
    }
}
