using System;
using System.Collections.Generic;

namespace MochiGrove.Gameplay.Runtime.Food
{
    public sealed class FoodDiet
    {
        public string Id { get; }
        public int EatTicks { get; }
        private readonly HashSet<FoodStage> stages;
        private readonly double maximumCelsius, comfortCelsius, warmthPerDegree, warmthCap, freshnessExponent;
        private readonly float satiety, health;

        public FoodDiet(string id, int eatTicks, float satiety, float health, double maximumCelsius,
            double comfortCelsius, double warmthPerDegree, double warmthCap, double freshnessExponent,
            params FoodStage[] stages)
        {
            Id = FoodMath.Id(id, nameof(id));
            if (eatTicks <= 0 || !float.IsFinite(satiety) || satiety < 0 || !float.IsFinite(health) ||
                !FoodMath.Celsius(maximumCelsius) || !FoodMath.Celsius(comfortCelsius) ||
                !double.IsFinite(warmthPerDegree) || warmthPerDegree < 0 ||
                !double.IsFinite(warmthCap) || warmthCap < 0 || warmthCap > float.MaxValue ||
                !double.IsFinite(freshnessExponent) || freshnessExponent <= 0 || stages == null || stages.Length == 0)
                throw new ArgumentException("Invalid food diet.");
            this.stages = new HashSet<FoodStage>(stages);
            foreach (var stage in this.stages)
                if (stage is < FoodStage.Raw or > FoodStage.Spoiled) throw new ArgumentException("Invalid food stage.");
            (EatTicks, this.satiety, this.health) = (eatTicks, satiety, health);
            this.freshnessExponent = freshnessExponent;
            (this.maximumCelsius, this.comfortCelsius, this.warmthPerDegree, this.warmthCap) =
                (maximumCelsius, comfortCelsius, warmthPerDegree, warmthCap);
        }

        internal bool TryMeal(FoodStage stage, double freshness, in FoodTemperature temperature, float? feedSatiety,
            out MealEffect meal)
        {
            meal = default;
            if (temperature.AmbientOnly || temperature.Celsius > maximumCelsius || !stages.Contains(stage))
                return false;
            double warmth = Math.Clamp((temperature.Celsius - comfortCelsius) * warmthPerDegree, 0, warmthCap);
            meal = new MealEffect((float)((feedSatiety ?? satiety) * Math.Pow(freshness, freshnessExponent)),
                (float)warmth, health);
            return true;
        }
    }
}
