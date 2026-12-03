using System;

namespace MochiGrove.Gameplay.Runtime.Food
{
    public readonly struct FoodRead
    {
        public readonly Guid InstanceId;
        public readonly string DefinitionId;
        public readonly FoodStage Stage;
        public readonly double Celsius, Freshness01, CookDose01, BurnDose01;
        public readonly bool TemperatureKnown;
        public readonly long Tick, Revision;

        public FoodRead(Guid instanceId, string definitionId, FoodStage stage, double celsius,
            double freshness01, double cookDose01, double burnDose01, bool temperatureKnown, long tick, long revision) =>
            (InstanceId, DefinitionId, Stage, Celsius, Freshness01, CookDose01, BurnDose01,
             TemperatureKnown, Tick, Revision) = (instanceId, definitionId, stage, celsius,
                freshness01, cookDose01, burnDose01, temperatureKnown, tick, revision);
    }
}
