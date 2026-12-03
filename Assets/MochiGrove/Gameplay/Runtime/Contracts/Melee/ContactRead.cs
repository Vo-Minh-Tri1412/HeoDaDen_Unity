using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Contracts.Melee
{
    /// <summary>The geometry adapter supplies contact reads for Melee resolution and prepared hit commits.</summary>
    public readonly struct ContactRead
    {
        public readonly SubjectRef? Recipient;
        public readonly ContactKind Kind;
        public readonly ushort TimeOfImpact;
        public readonly int Priority;
        public readonly string RegionId, FeatureId, PartId, SurfaceId;
        public readonly (float x, float y, float z) Point, Incoming;
        public ContactRead(SubjectRef? recipient, ContactKind kind, ushort timeOfImpact, int priority,
            string regionId, string featureId, string partId, string surfaceId,
            (float x, float y, float z) point, (float x, float y, float z) incoming) =>
            (Recipient, Kind, TimeOfImpact, Priority, RegionId, FeatureId, PartId, SurfaceId, Point, Incoming) =
            (recipient, kind, timeOfImpact, priority, regionId, featureId, partId, surfaceId, point, incoming);
    }
}
