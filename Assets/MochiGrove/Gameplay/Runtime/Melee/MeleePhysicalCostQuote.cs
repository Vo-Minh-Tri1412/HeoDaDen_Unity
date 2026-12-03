using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    public readonly struct MeleePhysicalCostQuote
    {
        internal readonly MeleeCombat Owner;
        internal readonly ActionEffectKey Key;
        internal readonly long Tick, Revision;
        internal readonly float BaseCost, Cost;

        internal MeleePhysicalCostQuote(MeleeCombat owner, in ActionEffectKey key, long tick, long revision,
            float baseCost, float cost) =>
            (Owner, Key, Tick, Revision, BaseCost, Cost) = (owner, key, tick, revision, baseCost, cost);
    }
}
