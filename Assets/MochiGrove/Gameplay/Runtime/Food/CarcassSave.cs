using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Food
{
    public sealed class CarcassSave
    {
        public HarvestSource Source { get; }
        public double Freshness { get; }
        public long Tick { get; }
        public IReadOnlyList<int> RemainingOrdinals { get; }
        public ActionEffectKey? Destruction { get; }

        public CarcassSave(in HarvestSource source, double freshness, long tick,
            IEnumerable<int> remainingOrdinals, ActionEffectKey? destruction)
        {
            (Source, Freshness, Tick, Destruction) = (source, freshness, tick, destruction);
            RemainingOrdinals = new List<int>(remainingOrdinals).AsReadOnly();
        }
    }
}
