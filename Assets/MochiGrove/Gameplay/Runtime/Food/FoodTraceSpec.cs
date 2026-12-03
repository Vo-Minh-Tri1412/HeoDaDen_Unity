using System;

namespace MochiGrove.Gameplay.Runtime.Food
{
    public readonly struct FoodTraceSpec
    {
        public readonly double Strength;
        public readonly float RangeMetres;
        public readonly int LifetimeTicks;

        public FoodTraceSpec(double strength, float rangeMetres, int lifetimeTicks)
        {
            if (!FoodMath.Unit(strength) || !float.IsFinite(rangeMetres) || rangeMetres < 0 || lifetimeTicks <= 0)
                throw new ArgumentOutOfRangeException(nameof(strength));
            (Strength, RangeMetres, LifetimeTicks) = (strength, rangeMetres, lifetimeTicks);
        }
    }
}
