using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Timing;

namespace MochiGrove.Gameplay.Runtime.Food
{
    internal sealed class CarcassYield
    {
        private readonly HashSet<int> remaining;
        internal readonly HarvestSource Source;
        internal readonly HarvestDefinition Definition;
        internal FoodTemperature? Temperature { get; private set; }
        internal double Freshness { get; private set; }
        internal ActionEffectKey? Destruction { get; private set; }
        internal bool Destroyed => Destruction.HasValue;
        internal long Tick { get; private set; }

        internal CarcassYield(in HarvestSource source, HarvestDefinition definition, FoodTemperature? temperature)
        {
            (Source, Definition, Temperature, Freshness, Tick) =
                (source, definition, temperature, definition.InitialFreshness, source.Tick);
            remaining = new HashSet<int>();
            foreach (var row in definition.Rows) remaining.Add(row.Ordinal);
        }

        internal CarcassYield(CarcassSave saved, HarvestDefinition definition, FoodTemperature? temperature)
        {
            (Source, Definition, Temperature, Freshness, Tick, Destruction) =
                (saved.Source, definition, temperature, saved.Freshness, saved.Tick, saved.Destruction);
            remaining = new HashSet<int>(saved.RemainingOrdinals);
        }

        internal bool Has(CutRow row) => row != null && remaining.Contains(row.Ordinal);
        internal void Take(CutRow row) => remaining.Remove(row.Ordinal);

        internal void Destroy(in ActionEffectKey key, long atTick)
        {
            Destruction = key;
            Tick = atTick;
            remaining.Clear();
        }

        internal void Advance(long endTick, FoodTemperature? sample)
        {
            Tick = endTick;
            Temperature = sample;
            if (sample.HasValue)
                Freshness = Math.Max(0, Freshness - Definition.FreshnessLoss.At(sample.Value.Celsius) *
                    SimulationClock.StepSeconds);
        }

        internal CarcassSave Capture()
        {
            var ordinals = new List<int>(remaining);
            ordinals.Sort();
            return new CarcassSave(Source, Freshness, Tick, ordinals, Destruction);
        }
    }
}
