using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Physics;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    internal sealed class EarthShapingInfluence : IWorldInfluence
    {
        private readonly EnvironmentWorldHost host;
        private readonly EnvironmentalMaterialDefinition material;
        private readonly Material visualMaterial;
        private readonly ActorPhysicsQuery targets = new(null, ~0);
        private readonly List<(float along, MatterVolume volume)> touches = new();
        private readonly HashSet<MatterVolume> candidates = new();
        private readonly LayerMask walls;
        private readonly LayerMask groundLayers;
        private readonly Vector3 moundSize;
        private readonly float radius;
        private float remaining;
        private MatterVolume source;

        internal EarthShapingInfluence(EnvironmentWorldHost host, EnvironmentalMaterialDefinition material,
            Material visualMaterial, float radius, float amount, Vector3 moundSize, LayerMask walls, LayerMask groundLayers)
        {
            this.host = host;
            this.material = material;
            this.visualMaterial = visualMaterial;
            this.radius = radius;
            remaining = amount;
            this.moundSize = moundSize;
            this.walls = walls;
            this.groundLayers = groundLayers;
        }

        public bool IsActive { get; private set; } = true;

        public bool Apply(Vector3 from, Vector3 to, double elapsedSeconds)
        {
            if (!IsActive || !host.Ready) return false;
            Vector3 segment = to - from;
            if (remaining <= .0001f || segment.sqrMagnitude <= .0001f) return true;

            TransferExistingMatter(from, to, segment);
            ShapeTerrainAlong(from, to, segment);
            return true;
        }

        public bool Contact(Collider surface, Vector3 point, Vector3 normal, Vector3 sourcePosition)
        {
            if (!IsActive || !host.Ready || remaining <= .0001f) return false;
            Vector3 heading = Vector3.ProjectOnPlane(point - sourcePosition, Vector3.up);
            if (heading.sqrMagnitude < .001f) heading = Vector3.forward;
            TryRaiseMound(point, Quaternion.LookRotation(heading));
            return true;
        }

        private void TransferExistingMatter(Vector3 from, Vector3 to, Vector3 segment)
        {
            touches.Clear();
            candidates.Clear();
            int count = targets.OverlapCapsule(from, to, radius, out var colliders, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var collider = colliders[i];
                var target = collider ? collider.GetComponentInParent<MatterVolume>() : null;
                if (!target || target.Material != material || target == source || candidates.Contains(target)) continue;
                Vector3 center = collider.bounds.center;
                float along = Mathf.Clamp01(Vector3.Dot(center - from, segment) / segment.sqrMagnitude);
                var origin = from + segment * along;
                if (Physics.Linecast(origin, collider.ClosestPoint(origin), out var hit, walls, QueryTriggerInteraction.Ignore) &&
                    !hit.collider.transform.IsChildOf(target.transform)) continue;
                candidates.Add(target);
                touches.Add((Vector3.Dot(center - from, segment), target));
            }
            touches.Sort((a, b) => a.along.CompareTo(b.along));
            foreach (var (_, target) in touches)
            {
                if (!source)
                {
                    if (target.Amount > .0001f) source = target;
                    continue;
                }
                remaining -= source.TransferTo(target, remaining);
                if (remaining <= .0001f || source.Amount <= .0001f) break;
            }
        }

        private void ShapeTerrainAlong(Vector3 from, Vector3 to, Vector3 segment)
        {
            if (host.DynamicMatter == null || remaining < .5f) return;
            Vector3 flat = Vector3.ProjectOnPlane(segment, Vector3.up);
            Quaternion yaw = flat.sqrMagnitude > .0001f ? Quaternion.LookRotation(flat) : Quaternion.identity;
            float distance = segment.magnitude;
            int steps = Mathf.Max(1, Mathf.CeilToInt(distance / (moundSize.x * .8f)));
            for (int i = 0; i <= steps && remaining >= .5f; i++)
            {
                Vector3 sample = Vector3.Lerp(from, to, (float)i / steps);
                TryRaiseMound(sample, yaw);
            }
        }

        private void TryRaiseMound(Vector3 sample, Quaternion yaw)
        {
            if (host.DynamicMatter == null || remaining < .5f) return;
            if (!Physics.Raycast(sample + Vector3.up * 2f, Vector3.down, out var ground, 5.5f, groundLayers,
                QueryTriggerInteraction.Ignore)) return;
            if (ground.collider.GetComponentInParent<MatterVolume>() ||
                ground.collider.GetComponentInParent<ThermalSupportTile>()) return;
            if (Vector3.Angle(ground.normal, Vector3.up) > 40f) return;
            if (host.DynamicMatter.HasEarthNear(ground.point, moundSize.x * .85f)) return;
            if (host.DynamicMatter.SpawnEarthMound(ground.point, yaw, moundSize, material, visualMaterial))
                remaining -= .75f;
        }

        public void Dispose() => IsActive = false;
    }
}
