using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.EggCondition
{
    public readonly struct EggImpactReceipt
    {
        public readonly ActionEffectKey Key;
        public readonly Guid Egg;
        public readonly long Tick;
        public readonly float Joules;
        public readonly bool Consumed;

        public EggImpactReceipt(ActionEffectKey key, Guid egg, long tick, float joules, bool consumed) =>
            (Key, Egg, Tick, Joules, Consumed) = (key, egg, tick, joules, consumed);

        internal bool Matches(in EggImpactReceipt other) =>
            Egg == other.Egg && Tick == other.Tick && Joules == other.Joules && Consumed == other.Consumed;
    }
}
