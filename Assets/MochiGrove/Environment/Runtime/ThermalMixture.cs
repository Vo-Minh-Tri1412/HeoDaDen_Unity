using System;

namespace MochiGrove.Environment.Runtime
{
    // Immutable local equilibrium curve. Every painted material fraction contributes to enthalpy.
    public sealed class ThermalMixture
    {
        private readonly ThermalMaterial[] materials;
        private readonly double[] weights;
        private readonly double[] transitions;
        public double MinimumCapacity { get; }
        public double Conductivity { get; }
        public string Signature { get; }
        public int Count => materials.Length;
        public ThermalMixture(ThermalMaterial material) : this(new[] { material }, new[] { 1.0 }) { }
        public ThermalMixture(ThermalMaterial[] values, double[] fractions)
        {
            if (values == null || fractions == null || values.Length == 0 || values.Length != fractions.Length || values.Length > 16)
                throw new ArgumentException("Mixture needs one to sixteen explicit material fractions.");
            materials = (ThermalMaterial[])values.Clone(); weights = (double[])fractions.Clone();
            double total = 0, resistance = 0; bool insulating = false;
            for (int i = 0; i < weights.Length; ++i)
            {
                if (string.IsNullOrEmpty(materials[i].Id) || !ThermalMaterial.Finite(weights[i]) || weights[i] < 0) throw new ArgumentException("Invalid mixture fraction.");
                total += weights[i];
            }
            if (!ThermalMaterial.Positive(total)) throw new ArgumentException("Mixture has no material.");
            var temperatures = new System.Collections.Generic.List<double>();
            var signature = new System.Text.StringBuilder();
            for (int i = 0; i < weights.Length; ++i)
            {
                weights[i] /= total; var m = materials[i];
                MinimumCapacity += weights[i] * Math.Min(m.SolidCapacity, m.LiquidCapacity);
                if (weights[i] > 0 && m.Conductivity == 0) insulating = true;
                else if (m.Conductivity > 0) resistance += weights[i] / m.Conductivity;
                if (weights[i] > 0 && m.HasTransition && !temperatures.Contains(m.TransitionC)) temperatures.Add(m.TransitionC);
                signature.Append(m.Id).Append('@').Append(m.Revision).Append(':').Append(BitConverter.DoubleToInt64Bits(weights[i]))
                    .Append(':').Append(BitConverter.DoubleToInt64Bits(m.SolidCapacity)).Append(':').Append(BitConverter.DoubleToInt64Bits(m.LiquidCapacity))
                    .Append(':').Append(BitConverter.DoubleToInt64Bits(m.Conductivity)).Append(':').Append(m.HasTransition)
                    .Append(':').Append(BitConverter.DoubleToInt64Bits(m.TransitionC)).Append(':').Append(BitConverter.DoubleToInt64Bits(m.LatentEnergy)).Append(';');
            }
            Conductivity = insulating || resistance == 0 ? 0 : 1 / resistance;
            Signature = signature.ToString(); temperatures.Sort(); transitions = temperatures.ToArray();
        }
        public double EnergyDensity(double temperatureC, double transitionFraction = 0)
        {
            if (transitions.Length == 0)
            {
                if (!ThermalMaterial.Finite(temperatureC) || temperatureC < ThermalMaterial.AbsoluteZeroC || !ThermalMaterial.Finite(transitionFraction) || transitionFraction < 0 || transitionFraction > 1)
                    throw new ArgumentOutOfRangeException(nameof(temperatureC));
                return MinimumCapacity * temperatureC;
            }
            double energy = 0;
            for (int i = 0; i < materials.Length; ++i) if (weights[i] > 0) energy += weights[i] * materials[i].EnergyDensity(temperatureC, transitionFraction);
            return energy;
        }
        public double Temperature(double energyDensity, out double liquidFraction)
        {
            if (!ThermalMaterial.Finite(energyDensity)) throw new ArgumentOutOfRangeException(nameof(energyDensity));
            if (transitions.Length == 0) { liquidFraction = 0; return energyDensity / MinimumCapacity; }
            for (int i = 0; i < transitions.Length; ++i)
            {
                double t = transitions[i], lower = EnergyDensity(t, 0), upper = EnergyDensity(t, 1);
                if (energyDensity < lower)
                {
                    double reference = i == 0 ? (t + ThermalMaterial.AbsoluteZeroC) * 0.5 : (transitions[i - 1] + t) * 0.5;
                    double result = reference + (energyDensity - EnergyDensity(reference)) / CapacityAt(reference);
                    liquidFraction = FractionAt(result, 0); return result;
                }
                if (energyDensity <= upper)
                {
                    liquidFraction = FractionAt(t, upper > lower ? (energyDensity - lower) / (upper - lower) : 0);
                    return t;
                }
            }
            double high = transitions.Length == 0 ? 0 : transitions[transitions.Length - 1] + 1;
            double temperature = high + (energyDensity - EnergyDensity(high)) / CapacityAt(high);
            liquidFraction = FractionAt(temperature, 1); return temperature;
        }
        internal double LiquidFractionAt(double temperature, double transitionFraction) => FractionAt(temperature, transitionFraction);
        public bool HasTransition => transitions.Length > 0;
        private double CapacityAt(double temperature)
        { double capacity = 0; for (int i = 0; i < materials.Length; ++i) capacity += weights[i] * materials[i].CapacityAt(temperature); return capacity; }
        private double FractionAt(double temperature, double fraction)
        {
            double amount = 0, total = 0;
            for (int i = 0; i < materials.Length; ++i)
            {
                var m = materials[i]; if (!m.HasTransition || weights[i] == 0) continue;
                total += weights[i]; amount += weights[i] * (temperature < m.TransitionC ? 0 : temperature > m.TransitionC ? 1 : fraction);
            }
            return total > 0 ? amount / total : 0;
        }
    }
}
