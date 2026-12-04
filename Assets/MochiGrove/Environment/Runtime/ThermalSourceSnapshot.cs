using System;

namespace MochiGrove.Environment.Runtime
{
    public readonly struct ThermalSourceSnapshot
    {
        public double PowerDensity { get; }
        public float Radius { get; }
        public float FalloffExponent { get; }
        public double MaximumSeconds { get; }
        public double PeakDeltaCelsius { get; }
        public ThermalSourceSnapshot(double wattsPerCubicMetre, float radius, float falloffExponent = 1, double maximumSeconds = 10, double peakDeltaCelsius = 0)
        {
            if (!ThermalMaterial.Finite(wattsPerCubicMetre) || wattsPerCubicMetre == 0 || !float.IsFinite(radius) || radius < 0.25f || radius > 25 ||
                !float.IsFinite(falloffExponent) || falloffExponent < 0 || falloffExponent > 8 || !ThermalMaterial.Positive(maximumSeconds) || maximumSeconds > 600 ||
                !double.IsFinite(peakDeltaCelsius) || (peakDeltaCelsius != 0 && Math.Sign(peakDeltaCelsius) != Math.Sign(wattsPerCubicMetre)))
                throw new ArgumentException("Invalid thermal source W/m3, radius or lifetime.");
            PeakDeltaCelsius = peakDeltaCelsius != 0 ? peakDeltaCelsius : Math.Clamp(wattsPerCubicMetre / 2000, -300, 300);
            PowerDensity = wattsPerCubicMetre; Radius = radius; FalloffExponent = falloffExponent; MaximumSeconds = maximumSeconds;
        }
        public ThermalSourceSnapshot ForFireSize(float extent)
        {
            double relativeSize = Math.Clamp(extent / 1.5, 0.15, 4);
            float scale = (float)Math.Sqrt(relativeSize);
            return new ThermalSourceSnapshot(PowerDensity, Math.Min(25, Radius * scale), FalloffExponent,
                MaximumSeconds, PeakDeltaCelsius * Math.Min(relativeSize, 2));
        }

        public bool IsValid => Radius >= 0.25f && PowerDensity != 0;
    }
}
