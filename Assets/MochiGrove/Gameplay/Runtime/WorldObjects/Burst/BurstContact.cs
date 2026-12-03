using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects.Burst
{
    public readonly struct BurstContact
    {
        public readonly string TargetId;
        public readonly SubjectRef? AttachedTo;
        public readonly Vector3 Point, SurfaceOffset;
        public readonly bool Eligible, Exposed;

        public BurstContact(string targetId, SubjectRef? attachedTo, Vector3 point, Vector3 surfaceOffset,
            bool eligible, bool exposed) =>
            (TargetId, AttachedTo, Point, SurfaceOffset, Eligible, Exposed) =
            (targetId, attachedTo, point, surfaceOffset, eligible, exposed);
    }
}
