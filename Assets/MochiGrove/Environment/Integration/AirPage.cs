using MochiGrove.Environment.Runtime;

namespace MochiGrove.Environment.Integration
{
    internal sealed class AirPage
    {
        internal const int Width = 8;
        internal readonly ThermalVolume[] Volumes = new ThermalVolume[Width * Width * Width];
        internal readonly bool[] Registered = new bool[Width * Width * Width];
    }
}
