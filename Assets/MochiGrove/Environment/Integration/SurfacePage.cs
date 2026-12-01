using MochiGrove.Environment.Runtime;

namespace MochiGrove.Environment.Integration
{
    internal sealed class SurfacePage
    {
        internal const int Width = 16;
        internal readonly float[] Heights = new float[Width * Width];
        internal readonly ThermalMixture[] Materials = new ThermalMixture[Width * Width];
        internal readonly ThermalVolume[] Volumes = new ThermalVolume[Width * Width];
        internal readonly ReactiveMaterialProfile[] Profiles = new ReactiveMaterialProfile[Width * Width];
        internal readonly bool[] Registered = new bool[Width * Width];
    }
}
