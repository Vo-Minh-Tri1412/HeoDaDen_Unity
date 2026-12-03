using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Timing;

namespace MochiGrove.Gameplay.Runtime.Food
{
    internal sealed class FoodPortion
    {
        private const double DoseTolerance = 1e-9;
        internal readonly Guid Id;
        internal readonly SubjectRef Subject;
        internal readonly FoodDefinition Definition;
        internal readonly ActionEffectKey Origin;
        private double freshness, cookDose, burnDose;
        private long tick, revision;
        internal FoodTemperature? Temperature { get; private set; }
        internal bool Heating { get; private set; }
        internal FoodStage Stage => freshness == 0 ? FoodStage.Spoiled : ThermalStage;
        internal FoodStage ThermalStage => burnDose == 1 ? FoodStage.Burnt : cookDose == 1 ? FoodStage.Cooked : FoodStage.Raw;
        internal double Freshness => freshness;

        internal FoodPortion(in FoodPortionSave saved, FoodDefinition definition, FoodTemperature? temperature)
        {
            (Id, Definition, Origin) = (saved.InstanceId, definition, saved.Origin);
            Subject = new SubjectRef(SubjectKind.WorldObject, Id.ToString("D"), 0);
            (freshness, cookDose, burnDose, tick, revision, Temperature) =
                (saved.Freshness, saved.CookDose, saved.BurnDose, saved.Tick, saved.Revision, temperature);
        }

        internal FoodRead Read() =>
            new(Id, Definition.Id, Stage, Temperature.GetValueOrDefault().Celsius, freshness, cookDose,
                burnDose, Temperature.HasValue && !Temperature.Value.AmbientOnly, tick, revision);

        internal FoodPortionSave Capture() => new(Id, Definition.Id, Origin, freshness, cookDose, burnDose, tick, revision);

        internal void Advance(long endTick, FoodTemperature? sample, out FoodRead? cooked, out FoodRead? burnt)
        {
            cooked = null;
            burnt = null;
            var previous = Stage;
            tick = endTick;
            revision++;
            Temperature = sample;
            Heating = false;
            if (!sample.HasValue) return;

            double celsius = sample.Value.Celsius;
            double freshnessRate = Definition.FreshnessLoss.At(celsius);
            double oldFreshness = freshness;
            freshness = Math.Max(0, freshness - freshnessRate * SimulationClock.StepSeconds);
            if (sample.Value.AmbientOnly) return;

            double cookRate = Definition.CookRate.At(celsius);
            double burnRate = Definition.BurnRate.At(celsius);
            double oldCook = cookDose;
            double oldBurn = burnDose;
            double timeToCook = TimeToLimit(cookDose, cookRate);
            double timeToBurn = TimeToLimit(burnDose, burnRate);
            cookDose = IntegrateDose(cookDose, cookRate);
            burnDose = IntegrateDose(burnDose, burnRate);
            Heating = burnDose > oldBurn || cookDose > oldCook && timeToCook < timeToBurn ||
                ThermalStage == FoodStage.Burnt && burnRate > 0;

            // Intermediate crossings are observable only before any higher-priority transition.
            double timeToSpoil = freshnessRate > 0 ? oldFreshness / freshnessRate : double.PositiveInfinity;
            if (previous == FoodStage.Raw && Stage != FoodStage.Cooked && cookDose == 1 &&
                (burnDose < 1 || timeToCook < timeToBurn) && (freshness > 0 || timeToCook < timeToSpoil))
            {
                double atCook = Math.Min(timeToCook, SimulationClock.StepSeconds);
                cooked = new FoodRead(Id, Definition.Id, FoodStage.Cooked, celsius,
                    Math.Max(0, oldFreshness - freshnessRate * atCook), 1, Math.Min(1, oldBurn + burnRate * atCook),
                    true, tick, revision);
            }
            if (previous is FoodStage.Raw or FoodStage.Cooked && Stage == FoodStage.Spoiled &&
                burnDose == 1 && timeToBurn < timeToSpoil)
            {
                double atBurn = Math.Min(timeToBurn, SimulationClock.StepSeconds);
                burnt = new FoodRead(Id, Definition.Id, FoodStage.Burnt, celsius,
                    Math.Max(0, oldFreshness - freshnessRate * atBurn), Math.Min(1, oldCook + cookRate * atBurn),
                    1, true, tick, revision);
            }
        }

        private static double TimeToLimit(double dose, double rate) =>
            rate > 0 ? (1 - dose) / rate : double.PositiveInfinity;

        private static double IntegrateDose(double dose, double rate)
        {
            double next = dose + rate * SimulationClock.StepSeconds;
            return next >= 1 - DoseTolerance ? 1 : next;
        }
    }
}
