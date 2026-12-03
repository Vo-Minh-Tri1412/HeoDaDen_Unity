using System;

namespace MochiGrove.Gameplay.Runtime.Food
{
    public readonly struct FoodOutput
    {
        public readonly Guid InstanceId;
        public readonly string ItemId, FoodDefinitionId;
        public readonly double InitialCelsius, InitialFreshness01;

        public FoodOutput(Guid instanceId, string itemId, string definitionId,
            double initialCelsius, double initialFreshness01) =>
            (InstanceId, ItemId, FoodDefinitionId, InitialCelsius, InitialFreshness01) =
            (instanceId, itemId, definitionId, initialCelsius, initialFreshness01);
    }
}
