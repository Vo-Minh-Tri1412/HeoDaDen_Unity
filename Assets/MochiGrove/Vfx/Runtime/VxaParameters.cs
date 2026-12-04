using UnityEngine;

namespace MochiGrove.Vfx.Runtime
{
    public struct VxaParameters
    {
        public float Intensity;
        public float Fuel;
        public VxaSurface Surface;
        // Local-space metres per second. +X is the authored flow axis for jets and gusts.
        public Vector3 Flow;
        // World radius supplied by the heat system. Zero means there is no warmth cue.
        public float WarmthRadius;

        public VxaParameters(float intensity, float fuel = 1f, VxaSurface surface = VxaSurface.Ground,
            Vector3 flow = default, float warmthRadius = 0f)
        {
            Intensity = intensity;
            Fuel = fuel;
            Surface = surface;
            Flow = flow;
            WarmthRadius = warmthRadius;
        }
    }
}
