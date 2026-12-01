using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Physics;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    internal sealed class MatterTransferInfluence : IWorldInfluence
    {
        private readonly EnvironmentalMaterialDefinition material;
        private readonly ActorPhysicsQuery targets = new(null, ~0);
        private readonly List<(float along, MatterVolume volume)> touches = new();
        private readonly HashSet<MatterVolume> candidates = new();
        private readonly LayerMask walls;
        private readonly float radius;
        private float remaining;
        private MatterVolume source;

        internal MatterTransferInfluence(EnvironmentalMaterialDefinition material, float radius, float amount, LayerMask walls)
        {
            this.material = material;
            this.radius = radius;
            remaining = amount;
            this.walls = walls;
        }

        public bool IsActive { get; private set; } = true;

        public bool Apply(Vector3 from, Vector3 to, double elapsedSeconds)
        {
            if (!IsActive) return false;
            Vector3 segment = to - from;
            if (remaining <= .0001f || segment.sqrMagnitude <= .0001f) return true;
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
            return true;
        }

        public void Dispose() => IsActive = false;
    }
}
