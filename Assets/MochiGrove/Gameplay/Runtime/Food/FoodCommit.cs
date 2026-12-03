using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Food
{
    public readonly struct FoodCommit
    {
        public readonly FoodRequest Request;
        public readonly ActionEffectKey Key;
        public readonly int YieldOrdinal;
        public readonly Guid FoodInstanceId;
        public readonly MealEffect Meal;
        public readonly long Tick, WorldRevision;

        public FoodCommit(in FoodRequest request, ActionEffectKey key, int yieldOrdinal, Guid foodInstanceId,
            MealEffect meal, long tick, long worldRevision) =>
            (Request, Key, YieldOrdinal, FoodInstanceId, Meal, Tick, WorldRevision) =
            (request, key, yieldOrdinal, foodInstanceId, meal, tick, worldRevision);
    }
}
