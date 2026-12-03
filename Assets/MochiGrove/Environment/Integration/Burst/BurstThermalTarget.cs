using MochiGrove.Environment.Runtime;

namespace MochiGrove.Environment.Integration.Burst
{
    public readonly struct BurstThermalTarget
    {
        public readonly EnvironmentKey Key;
        public readonly ThermalVolume Volume;
        public readonly bool BelongsToCaster;

        public BurstThermalTarget(EnvironmentKey key, in ThermalVolume volume, bool belongsToCaster) =>
            (Key, Volume, BelongsToCaster) = (key, volume, belongsToCaster);
    }
}
