namespace MochiGrove.Environment.Runtime
{
    internal sealed class ThermalNode
    {
        internal EnvironmentKey Key;
        internal EnvironmentRegion Region;
        internal ThermalMixture Material;
        internal double Volume, Energy, BaselineEnergy, BaselineDensity, Temperature;
        internal double StartingCelsius, StartingLiquidFraction, LiquidFraction, LocalDeltaCelsius;
        internal bool Active, Destroyed, Bound, HasPending;
        internal long Generation;
        internal int SolverIndex;
        internal double[] Pending;
        internal ThermalSnapshot Snapshot(bool localHeat = false)
        {
            if (localHeat)
                return new ThermalSnapshot(Key, Region, 0, Volume, Temperature, LiquidFraction,
                    Material.HasTransition, Active, Destroyed, Generation, LocalDeltaCelsius);
            double fraction = 0;
            double temperature = Volume > 0 ? Material.Temperature(Energy / Volume, out fraction) : Temperature;
            return new ThermalSnapshot(Key, Region, Energy, Volume, temperature, fraction, Material.HasTransition, Active, Destroyed, Generation);
        }
    }
}
