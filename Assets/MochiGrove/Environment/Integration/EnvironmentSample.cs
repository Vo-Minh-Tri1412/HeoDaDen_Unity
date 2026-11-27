using MochiGrove.Environment.Runtime;

namespace MochiGrove.Environment.Integration
{
    internal readonly struct EnvironmentSample
    {
        internal EnvironmentKey Key { get; }
        internal ThermalVolume Volume { get; }
        internal ThermalMixture Material { get; }
        internal EnvironmentSample(EnvironmentKey key, ThermalVolume volume, ThermalMixture material)
        { Key = key; Volume = volume; Material = material; }
    }
}
