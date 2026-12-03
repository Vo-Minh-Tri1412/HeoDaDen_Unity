using UnityEngine;

namespace MochiGrove.PlayerMap.Runtime
{
    public readonly struct KnownArea
    {
        public readonly string RegionId;
        public readonly Vector3? LocalPointMeters;
        public readonly float RadiusMeters;
        public readonly float? HeadingDegrees;

        public KnownArea(string regionId, Vector3? localPointMeters, float radiusMeters, float? headingDegrees) =>
            (RegionId, LocalPointMeters, RadiusMeters, HeadingDegrees) =
            (regionId, localPointMeters, radiusMeters, headingDegrees);

        internal bool IsValid => !string.IsNullOrWhiteSpace(RegionId) &&
            float.IsFinite(RadiusMeters) && RadiusMeters >= 0 &&
            (!HeadingDegrees.HasValue || (LocalPointMeters.HasValue && float.IsFinite(HeadingDegrees.Value))) &&
            (LocalPointMeters is not Vector3 point ||
                (float.IsFinite(point.x) && float.IsFinite(point.y) && float.IsFinite(point.z)));
    }
}
