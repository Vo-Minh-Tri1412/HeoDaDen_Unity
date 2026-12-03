using UnityEngine;

namespace MochiGrove.Environment.Runtime.Burst
{
    public readonly struct BurstRingSpec
    {
        public readonly string Id, MaterialId, RegionId;
        public readonly Vector3 Centre, Up;
        public readonly float Radius, Thickness, Height, MaximumArcLength, MaximumSlope;

        public BurstRingSpec(string id, string materialId, string regionId, Vector3 centre, Vector3 up, float radius,
            float thickness, float height, float maximumArcLength, float maximumSlope)
        {
            Id = id;
            MaterialId = materialId;
            RegionId = regionId;
            Centre = centre;
            Up = up;
            Radius = radius;
            Thickness = thickness;
            Height = height;
            MaximumArcLength = maximumArcLength;
            MaximumSlope = maximumSlope;
        }
    }
}
