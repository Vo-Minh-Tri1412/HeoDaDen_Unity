using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Physics
{
    public sealed class ActorPhysicsQuery
    {
        private readonly RaycastHit[] hits = new RaycastHit[64];
        private readonly Collider[] overlaps = new Collider[64];
        private readonly Transform owner;
        private readonly int mask;

        public ActorPhysicsQuery(Transform ownerRoot, int collisionMask) { owner = ownerRoot; mask = collisionMask; }

        public bool Raycast(Ray ray, float distance, out RaycastHit nearest)
        {
            int count = UnityEngine.Physics.RaycastNonAlloc(ray, hits, distance, mask, QueryTriggerInteraction.Ignore);
            // NonAlloc results are unordered and may omit the nearest hit on overflow.
            // A rare allocating fallback preserves correctness instead of firing through dense geometry.
            if (count == hits.Length)
            {
                var all = UnityEngine.Physics.RaycastAll(ray, distance, mask, QueryTriggerInteraction.Ignore);
                return Nearest(all, all.Length, out nearest);
            }
            return Nearest(hits, count, out nearest);
        }

        public bool SphereCast(Ray ray, float radius, float distance, out RaycastHit nearest)
        {
            int count = UnityEngine.Physics.SphereCastNonAlloc(ray, radius, hits, distance, mask, QueryTriggerInteraction.Ignore);
            if (count == hits.Length)
            {
                var all = UnityEngine.Physics.SphereCastAll(ray, radius, distance, mask, QueryTriggerInteraction.Ignore);
                return Nearest(all, all.Length, out nearest);
            }
            return Nearest(hits, count, out nearest);
        }

        public bool OverlapsWorld(Vector3 point, float radius)
            => TryOverlap(point, radius, out _);

        public bool TryOverlap(Vector3 point, float radius, out Collider nearest)
        {
            int count = UnityEngine.Physics.OverlapSphereNonAlloc(point, radius, overlaps, mask, QueryTriggerInteraction.Ignore);
            Collider[] candidates = overlaps;
            if (count == overlaps.Length)
            {
                candidates = UnityEngine.Physics.OverlapSphere(point, radius, mask, QueryTriggerInteraction.Ignore);
                count = candidates.Length;
            }
            nearest = null; float best = float.PositiveInfinity;
            for (int i = 0; i < count; ++i)
            {
                var collider = candidates[i];
                if (IsOwner(collider)) continue;
                float distance = (collider.ClosestPoint(point) - point).sqrMagnitude;
                if (nearest != null && (distance > best || (distance == best && collider.GetEntityId().CompareTo(nearest.GetEntityId()) >= 0))) continue;
                nearest = collider; best = distance;
            }
            return nearest != null;
        }

        public int OverlapCapsule(Vector3 start, Vector3 end, float radius, out Collider[] results,
            QueryTriggerInteraction triggers = QueryTriggerInteraction.Ignore)
        {
            int count = UnityEngine.Physics.OverlapCapsuleNonAlloc(start, end, radius, overlaps, mask, triggers);
            results = overlaps;
            if (count != overlaps.Length) return count;
            results = UnityEngine.Physics.OverlapCapsule(start, end, radius, mask, triggers);
            return results.Length;
        }

        private bool Nearest(RaycastHit[] candidates, int count, out RaycastHit nearest)
        {
            nearest = default;
            bool found = false;
            for (int i = 0; i < count; ++i)
            {
                var candidate = candidates[i];
                if (candidate.collider == null || IsOwner(candidate.collider) || (found && candidate.distance >= nearest.distance)) continue;
                nearest = candidate; found = true;
            }
            return found;
        }

        private bool IsOwner(Collider collider) => collider == null || (owner != null && collider.transform.IsChildOf(owner));
    }
}
