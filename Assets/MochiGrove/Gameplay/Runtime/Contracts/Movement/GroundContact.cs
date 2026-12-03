using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Contracts.Movement
{
    /// <summary>The motor commits a support contact for Information traces and spatial audio.</summary>
    public readonly struct GroundContact
    {
        public readonly ActionEffectKey Key;
        public readonly string RegionId, PartId, SurfaceId;
        public readonly Vector3 Position;
        public readonly long Tick;
        public GroundContact(ActionEffectKey key, string regionId, string partId, string surfaceId,
            Vector3 position, long tick) =>
            (Key, RegionId, PartId, SurfaceId, Position, Tick) = (key, regionId, partId, surfaceId, position, tick);
    }
}
