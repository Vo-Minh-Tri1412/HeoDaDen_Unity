using System;

namespace MochiGrove.Environment.Runtime
{
    public readonly struct ThermalSourceSnapshot
    {
        public double PowerDensity { get; }
        public float Radius { get; }
        public float FalloffExponent { get; }
        public double MaximumSeconds { get; }
        public ThermalSourceSnapshot(double wattsPerCubicMetre, float radius, float falloffExponent = 1, double maximumSeconds = 10)
        {
            if (!ThermalMaterial.Finite(wattsPerCubicMetre) || wattsPerCubicMetre == 0 || !float.IsFinite(radius) || radius < 0.25f || radius > 25 ||
                !float.IsFinite(falloffExponent) || falloffExponent < 0 || falloffExponent > 8 || !ThermalMaterial.Positive(maximumSeconds) || maximumSeconds > 600)
                throw new ArgumentException("Invalid thermal source W/m3, radius or lifetime.");
            PowerDensity = wattsPerCubicMetre; Radius = radius; FalloffExponent = falloffExponent; MaximumSeconds = maximumSeconds;
        }
        public bool IsValid => Radius >= 0.25f && PowerDensity != 0;
    }
}
