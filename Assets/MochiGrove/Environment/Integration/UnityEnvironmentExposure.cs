using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Physics;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    internal sealed class UnityEnvironmentExposure : IUniformEnvironmentExposure
    {
        private readonly EnvironmentWorldHost host;
        private readonly ActorPhysicsQuery physics;
        private Collider containing;
        private UnityExposureCandidate[] candidates = new UnityExposureCandidate[64];
        private int candidateCount;
        private bool hasGroundCeiling;
        private float groundCeiling;
        internal UnityEnvironmentExposure(EnvironmentWorldHost owner)
        { host = owner; physics = new ActorPhysicsQuery(null, owner.OcclusionMask); }
        internal void BeginSample(Vector3 source, float radius)
        {
            EndInterval();
            physics.TryOverlap(source, 0.001f, out containing);
            int count = physics.OverlapCapsule(source, source, radius, out var colliders);
            if (candidates.Length < count) candidates = new UnityExposureCandidate[Mathf.NextPowerOfTwo(count)];
            candidateCount = count;
            for (int i = 0; i < count; ++i) candidates[i] = new UnityExposureCandidate(colliders[i], host.Terrain.OwnsTerrain(colliders[i]));
            hasGroundCeiling = host.Terrain.TryGroundCeiling(new Bounds(source, Vector3.one * radius * 2), out groundCeiling);
        }
        internal void EndInterval() { System.Array.Clear(candidates, 0, candidateCount); candidateCount = 0; containing = null; }
        public bool TryUniformExposure(Vector3 source, Bounds region, EnvironmentKey target, out bool exposed)
        {
            exposed = false;
            if (containing != null && (!host.Bodies.TryKey(containing, out var inside) || !inside.Equals(target))) return true;
            bool above = hasGroundCeiling && source.y > groundCeiling + 0.001f && region.min.y > groundCeiling + 0.001f;
            bool terrainReceiver = target.Kind == EnvironmentKind.Surface && host.Grid.X(source.x) == target.X && host.Grid.Z(source.z) == target.Z &&
                host.Grid.X(region.min.x) == target.X && host.Grid.X(region.max.x) == target.X && host.Grid.Z(region.min.z) == target.Z && host.Grid.Z(region.max.z) == target.Z;
            if (target.Kind == EnvironmentKind.Air && (!above || host.Bodies.MightOccupy(region))) return false;
            var visibility = region; visibility.Encapsulate(source);
            for (int i = 0; i < candidateCount; ++i)
            {
                var candidate = candidates[i];
                if (candidate.Collider == null || ((above || terrainReceiver) && candidate.OwnedTerrain) ||
                    (host.Bodies.TryKey(candidate.Collider, out var key) && key.Equals(target))) continue;
                if (visibility.Intersects(candidate.Bounds)) return false;
            }
            exposed = true; return true;
        }
        public bool Exposed(Vector3 source, Vector3 sample, EnvironmentKey target)
        {
            if (target.Kind == EnvironmentKind.Air)
            {
                if (hasGroundCeiling && sample.y > groundCeiling + 0.001f)
                { if (host.Bodies.Occupies(sample)) return false; }
                else if (!host.Terrain.IsAir(sample)) return false;
            }
            if (containing != null)
            {
                // Unity raycasts do not report a collider containing their origin. Treat it explicitly.
                if (!host.Bodies.TryKey(containing, out var sourceMatter) || !sourceMatter.Equals(target)) return false;
            }
            Vector3 delta = sample - source; float length = delta.magnitude;
            if (length <= 0.0001f) return true;
            bool aboveTerrain = hasGroundCeiling && source.y > groundCeiling + 0.001f && sample.y > groundCeiling + 0.001f;
            var ray = new Ray(source, delta / length); float maximum = Mathf.Max(0, length - 0.001f);
            Collider blocker = null; Vector3 point = default;
            for (int i = 0; i < candidateCount; ++i)
            {
                var candidate = candidates[i];
                if (candidate.Collider == null || (aboveTerrain && candidate.OwnedTerrain) ||
                    !candidate.Bounds.IntersectRay(ray, out float entry) || entry > maximum) continue;
                if (!candidate.Collider.Raycast(ray, out var hit, maximum)) continue;
                if (blocker != null && hit.distance >= maximum) continue;
                maximum = hit.distance; blocker = candidate.Collider; point = hit.point;
            }
            if (blocker == null) return true;
            if (host.Bodies.TryKey(blocker, out var receiver)) return receiver.Equals(target);
            if (target.Kind == EnvironmentKind.Surface && blocker is TerrainCollider)
                return host.Grid.X(point.x) == target.X && host.Grid.Z(point.z) == target.Z;
            return false;
        }
    }
}
