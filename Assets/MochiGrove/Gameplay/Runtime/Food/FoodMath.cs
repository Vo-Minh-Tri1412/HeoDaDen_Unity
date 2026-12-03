using System;

namespace MochiGrove.Gameplay.Runtime.Food
{
    internal static class FoodMath
    {
        internal static bool Unit(double value) => value >= 0 && value <= 1;
        internal static bool Celsius(double value) => double.IsFinite(value) && value >= -273.15;
        internal static double Clamp01(double value) => Math.Clamp(value, 0, 1);

        internal static string Id(string value, string name) =>
            !string.IsNullOrWhiteSpace(value) ? value : throw new ArgumentException("Missing definition ID.", name);
    }
}
