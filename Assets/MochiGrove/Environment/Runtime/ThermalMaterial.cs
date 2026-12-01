using System;

namespace MochiGrove.Environment.Runtime
{
    // Volumetric heat capacities J/(m3.K), conductivity W/(m.K), latent energy J/m3.
    public readonly struct ThermalMaterial
    {
        public const double AbsoluteZeroC = -273.15;
        public string Id { get; }
        public int Revision { get; }
        public double SolidCapacity { get; }
        public double LiquidCapacity { get; }
        public double Conductivity { get; }
        public bool HasTransition { get; }
        public double TransitionC { get; }
        public double LatentEnergy { get; }
        public ThermalMaterial(string id, int revision, double capacity, double conductivity,
            bool transition = false, double transitionC = 0, double latentEnergy = 0, double liquidCapacity = 0)
        {
            if (string.IsNullOrWhiteSpace(id) || revision < 1 || !Positive(capacity) || !Finite(conductivity) || conductivity < 0 ||
                (transition && (!Finite(transitionC) || transitionC < AbsoluteZeroC || !Positive(latentEnergy) || !Positive(liquidCapacity))))
                throw new ArgumentException("Invalid thermal material SI properties/revision.");
            Id = id; Revision = revision; SolidCapacity = capacity; Conductivity = conductivity;
            HasTransition = transition; TransitionC = transitionC;
            LatentEnergy = transition ? latentEnergy : 0; LiquidCapacity = transition ? liquidCapacity : capacity;
        }
        public double EnergyDensity(double temperatureC, double transitionFraction = 0)
        {
            if (!Finite(temperatureC) || temperatureC < AbsoluteZeroC || !Finite(transitionFraction) || transitionFraction < 0 || transitionFraction > 1)
                throw new ArgumentOutOfRangeException(nameof(temperatureC));
            if (!HasTransition) return SolidCapacity * temperatureC;
            if (temperatureC < TransitionC) return SolidCapacity * (temperatureC - TransitionC);
            if (temperatureC > TransitionC) return LatentEnergy + LiquidCapacity * (temperatureC - TransitionC);
            return transitionFraction * LatentEnergy;
        }
        public double CapacityAt(double temperatureC) => HasTransition && temperatureC > TransitionC ? LiquidCapacity : SolidCapacity;
        internal static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
        internal static bool Positive(double value) => Finite(value) && value > 0;
    }
}
