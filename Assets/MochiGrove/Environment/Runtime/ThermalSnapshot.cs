namespace MochiGrove.Environment.Runtime
{
    public readonly struct ThermalSnapshot
    {
        public EnvironmentKey Key { get; }
        public EnvironmentRegion Region { get; }
        public double EnergyJoules { get; }
        public double TemperatureCelsius { get; }
        public double LiquidFraction { get; }
        public double Volume { get; }
        public ThermalPhase Phase { get; }
        public bool Active { get; }
        public bool Destroyed { get; }
        public long Generation { get; }
        internal ThermalSnapshot(EnvironmentKey key, EnvironmentRegion region, double energy, double volume,
            double temperature, double fraction, bool transition, bool active, bool destroyed, long generation)
        {
            Key = key; Region = region; EnergyJoules = energy; Volume = volume; TemperatureCelsius = temperature;
            LiquidFraction = fraction; Active = active; Destroyed = destroyed; Generation = generation;
            Phase = !transition ? ThermalPhase.NoTransition : fraction <= 0 ? ThermalPhase.Solid : fraction >= 1 ? ThermalPhase.Liquid : ThermalPhase.Mixed;
        }
    }
}
