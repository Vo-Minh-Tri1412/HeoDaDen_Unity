using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [DisallowMultipleComponent]
    public sealed class ForestPilotTree : MonoBehaviour
    {
        [SerializeField] private string treeId;
        [SerializeField] private Transform pivot;
        [SerializeField] private CapsuleCollider trunk;
        [SerializeField] private float trunkLength = 5f;
        [SerializeField] private LayerMask blockers = 1;
        private readonly Collider[] overlap = new Collider[24];
        private ForestPilotContent owner;
        public const string PilotStableId = "v004/04_06/B-small-01";
        internal string Id => treeId;
        internal CapsuleCollider Trunk => trunk;
        internal bool Fallen { get; private set; }

        internal void Bind(ForestPilotContent context) => owner = context;

        internal bool TryFall(Vector3 movement, TitanV004Field field)
        {
            if (Fallen || owner == null || !owner.Active) return false;
            Vector3 forward = Vector3.ProjectOnPlane(movement, Vector3.up).normalized;
            if (forward.sqrMagnitude < .99f) return false;
            return TryDirection(Quaternion.Euler(0, 82, 0) * forward, field) ||
                TryDirection(Quaternion.Euler(0, -82, 0) * forward, field);
        }

        private bool TryDirection(Vector3 direction, TitanV004Field field)
        {
            Vector3 root = pivot.position;
            Vector3 at = root + direction * trunkLength;
            if (!field.AllowsPlayer(at) || field.InWetChannel(at) || !field.TrySurface(at, out var ground)) return false;
            Vector3 end = ground.point + Vector3.up * (trunk.radius + .17f);
            Vector3 slope = end - root;
            float tilt = Vector3.Angle(Vector3.up, slope);
            if (tilt < 68 || tilt > 110) return false;
            int count = Physics.OverlapCapsuleNonAlloc(root + slope.normalized * .4f, end,
                trunk.radius + .12f, overlap, blockers, QueryTriggerInteraction.Ignore);
            if (count == overlap.Length) return false;
            for (int i = 0; i < count; ++i)
                if (overlap[i] != trunk && overlap[i] is not TerrainCollider) return false;
            // Prevent the trunk from sinking through an intermediate rise.
            Vector3 middle = (root + end) * .5f;
            if (!field.TrySurface(middle, out var support) || support.point.y > middle.y + .25f) return false;
            float yaw = Vector3.SignedAngle(Vector3.forward, direction, Vector3.up);
            if (!owner.RememberFall(treeId, yaw, tilt)) return false;
            ApplyFall(yaw, tilt);
            return true;
        }

        internal void ApplyFall(float yaw, float tilt)
        {
            Quaternion heading = Quaternion.Euler(0, yaw, 0);
            pivot.rotation = heading * Quaternion.Euler(tilt, 0, 0);
            Fallen = true;
            Physics.SyncTransforms();
        }
    }
}
