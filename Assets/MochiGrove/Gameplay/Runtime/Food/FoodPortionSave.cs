using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Food
{
    public readonly struct FoodPortionSave
    {
        public readonly Guid InstanceId;
        public readonly string DefinitionId;
        public readonly ActionEffectKey Origin;
        public readonly double Freshness, CookDose, BurnDose;
        public readonly long Tick, Revision;

        public FoodPortionSave(Guid instanceId, string definitionId, ActionEffectKey origin, double freshness,
            double cookDose, double burnDose, long tick, long revision) =>
            (InstanceId, DefinitionId, Origin, Freshness, CookDose, BurnDose, Tick, Revision) =
            (instanceId, definitionId, origin, freshness, cookDose, burnDose, tick, revision);
    }
}
