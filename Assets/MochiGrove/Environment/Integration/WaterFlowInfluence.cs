using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Physics;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    internal sealed class WaterFlowInfluence : IWorldInfluence
    {
        private readonly EnvironmentWorldHost host;
        private readonly EnvironmentalMaterialDefinition material;
        private readonly Material waterVisual;
        private readonly Material iceVisual;
        private readonly ActorPhysicsQuery targets = new(null, ~0);
        private readonly List<(float along, MatterVolume volume)> touches = new();
        private readonly HashSet<MatterVolume> candidates = new();
        private readonly LayerMask walls;
        private readonly LayerMask groundLayers;
        private readonly HashSet<IElementalReactive> wettedActors = new();
        private readonly Vector3 puddleSize;
        private readonly float radius;
        private float remaining;
        private MatterVolume source;

        internal WaterFlowInfluence(EnvironmentWorldHost host, EnvironmentalMaterialDefinition material,
            Material waterVisual, Material iceVisual, float radius, float amount, Vector3 puddleSize,
            LayerMask walls, LayerMask groundLayers)
        {
            this.host = host;
            this.material = material;
            this.waterVisual = waterVisual;
            this.iceVisual = iceVisual;
            this.radius = radius;
            remaining = amount;
            this.puddleSize = puddleSize;
            this.walls = walls;
            this.groundLayers = groundLayers;
        }

        public bool IsActive { get; private set; } = true;

        public bool Apply(Vector3 from, Vector3 to, double elapsedSeconds)
        {
            if (!IsActive || !host.Ready) return false;
            Vector3 segment = to - from;
            if (segment.sqrMagnitude <= .0001f) return true;

            var swept = new Bounds(from, Vector3.zero);
            swept.Encapsulate(to);
            swept.Expand(radius * 2f);
            host.ActivateMatter(swept);

            QuenchAlong(from, to, segment);
            if (remaining > .0001f)
            {
                TransferExistingMatter(from, to, segment);
                FormPuddlesAlong(from, to, segment);
            }
            return true;
        }

        public bool Contact(Collider surface, Vector3 point, Vector3 normal, Vector3 sourcePosition)
        {
            if (!IsActive || !host.Ready) return false;
            host.ActivateMatter(new Bounds(point, Vector3.one * (radius * 2f)));
            host.SurfaceField?.StampWet(point, radius);
            if (surface)
            {
                var directFuel = surface.GetComponentInParent<CombustibleBody>();
                if (directFuel) directFuel.QuenchByWater(point);
                var driver = surface.GetComponentInParent<MatterStateDriver>();
                if (driver) driver.ApplyWet(0.75f, point);
            }
            QuenchAt(point);
            TrySpawnPuddle(point);
            return true;
        }

        private void QuenchAlong(Vector3 from, Vector3 to, Vector3 segment)
        {
            int count = targets.OverlapCapsule(from, to, radius, out var colliders, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var collider = colliders[i];
                if (!collider) continue;
                float along = Mathf.Clamp01(Vector3.Dot(collider.bounds.center - from, segment) / segment.sqrMagnitude);
                Vector3 origin = from + segment * along;
                if (collider.GetComponentInParent<IElementalReactive>() is Component actor && actor &&
                    wettedActors.Add((IElementalReactive)actor) &&
                    (!Physics.Linecast(origin, collider.ClosestPoint(origin), out var actorHit, walls, QueryTriggerInteraction.Ignore) ||
                     actorHit.collider.transform.IsChildOf(actor.transform)))
                    ((IElementalReactive)actor).ApplyWet(8f, origin);
                var driver = collider.GetComponentInParent<MatterStateDriver>();
                if (driver &&
                    (!Physics.Linecast(origin, collider.ClosestPoint(origin), out var dHit, walls, QueryTriggerInteraction.Ignore) ||
                     dHit.collider.transform.IsChildOf(driver.transform)))
                    driver.ApplyWet(0.75f, collider.ClosestPoint(origin));
                var fuel = collider.GetComponentInParent<CombustibleBody>();
                if (!fuel || !fuel.IsBurning) continue;
                if (Physics.Linecast(origin, collider.ClosestPoint(origin), out var hit, walls, QueryTriggerInteraction.Ignore) &&
                    !hit.collider.transform.IsChildOf(fuel.transform)) continue;
                fuel.QuenchByWater(collider.ClosestPoint(origin));
            }
        }

        private void QuenchAt(Vector3 point)
        {
            int count = targets.OverlapCapsule(point, point, radius, out var colliders, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var collider = colliders[i];
                if (!collider) continue;
                if (collider.GetComponentInParent<IElementalReactive>() is Component actor && actor &&
                    wettedActors.Add((IElementalReactive)actor) &&
                    (!Physics.Linecast(point, collider.ClosestPoint(point), out var actorHit, walls, QueryTriggerInteraction.Ignore) ||
                     actorHit.collider.transform.IsChildOf(actor.transform)))
                    ((IElementalReactive)actor).ApplyWet(8f, point);
                var driver = collider.GetComponentInParent<MatterStateDriver>();
                if (driver &&
                    (!Physics.Linecast(point, collider.ClosestPoint(point), out var dHit, walls, QueryTriggerInteraction.Ignore) ||
                     dHit.collider.transform.IsChildOf(driver.transform)))
                    driver.ApplyWet(0.75f, collider.ClosestPoint(point));
                var fuel = collider.GetComponentInParent<CombustibleBody>();
                if (!fuel || !fuel.IsBurning) continue;
                if (Physics.Linecast(point, collider.ClosestPoint(point), out var hit, walls, QueryTriggerInteraction.Ignore) &&
                    !hit.collider.transform.IsChildOf(fuel.transform)) continue;
                fuel.QuenchByWater(collider.ClosestPoint(point));
            }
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

        private void FormPuddlesAlong(Vector3 from, Vector3 to, Vector3 segment)
        {
            if (host.DynamicMatter == null || remaining < .5f) return;
            int steps = Mathf.Max(1, Mathf.CeilToInt(segment.magnitude / (puddleSize.x * .8f)));
            for (int i = 0; i <= steps && remaining >= .5f; i++)
                TrySpawnPuddle(Vector3.Lerp(from, to, (float)i / steps));
        }

        private void TrySpawnPuddle(Vector3 sample)
        {
            if (host.DynamicMatter == null || remaining < .5f) return;
            if (!Physics.Raycast(sample + Vector3.up * 2f, Vector3.down, out var ground, 5.5f, groundLayers,
                QueryTriggerInteraction.Ignore)) return;
            if (ground.collider.GetComponentInParent<MatterVolume>() ||
                ground.collider.GetComponentInParent<ThermalSupportTile>() ||
                ground.collider.GetComponentInParent<CombustibleBody>()) return;
            var matter = ground.collider.GetComponentInParent<ReactiveMatter>();
            if (matter && !ground.collider.isTrigger) return;
            if (Vector3.Angle(ground.normal, Vector3.up) > 35f) return;
            if (host.DynamicMatter.HasWaterNear(ground.point, puddleSize.x * .85f)) return;
            if (host.DynamicMatter.SpawnWaterPool(ground.point, puddleSize, material, waterVisual, iceVisual))
                remaining -= .75f;
        }

        public void Dispose()
        {
            wettedActors.Clear();
            IsActive = false;
        }
    }
}
