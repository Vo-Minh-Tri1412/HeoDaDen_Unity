using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    internal readonly struct UnityExposureCandidate
    {
        internal readonly Collider Collider;
        internal readonly Bounds Bounds;
        internal readonly bool OwnedTerrain;
        internal UnityExposureCandidate(Collider collider, bool ownedTerrain)
        { Collider = collider; Bounds = collider.bounds; OwnedTerrain = ownedTerrain; }
    }
}
