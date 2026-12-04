using System;
using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Physics;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    internal sealed class ThermalWorldInfluence : IWorldInfluence
    {
        private const double MaxStepSeconds = .95;
        private readonly EnvironmentWorldHost host;
        private readonly IThermalInfluence source;
        private readonly double impactSeconds;
        private readonly float radius;
        private readonly ThermalSourceSnapshot profile;
        private double PowerDensity => profile.PowerDensity;
        private readonly bool depositsHeat;
        private readonly ActorPhysicsQuery targets = new(null, ~0);
        private readonly HashSet<IElementalReactive> notified = new();

        private ThermalWorldInfluence(EnvironmentWorldHost host, IThermalInfluence source, double impactSeconds,
            ThermalSourceSnapshot profile)
        {
            this.host = host;
            this.source = source;
            this.impactSeconds = impactSeconds;
            this.profile = profile;
            radius = profile.Radius;
            depositsHeat = PowerDensity > 0;
        }

        internal static ThermalWorldInfluence Open(EnvironmentWorldHost host, in WorldInfluenceContext context,
            ThermalSourceSnapshot profile, double impactSeconds)
        {
            if (!double.IsFinite(impactSeconds) || impactSeconds < 0 ||
                context.MaximumTravelSeconds + impactSeconds > profile.MaximumSeconds)
                throw new InvalidOperationException("The thermal source must cover the transport and its contact exposure.");
            var footprint = context.Footprint;
            footprint.Expand(profile.Radius * 2);
            var owner = new Guid(context.ActorId, 0x0C01, checked((short)context.EffectIndex), new byte[8]);
            var router = host.Influences as EnvironmentInfluenceRouter;
            IThermalInfluence lease;
            var result = router != null
                ? router.TryOpen(new SourceIdentity(owner, context.ExecutionId), profile, footprint, context.Path, out lease)
                : host.Influences.TryOpen(new SourceIdentity(owner, context.ExecutionId), profile, footprint, out lease);
            if (result != ThermalFailure.None) throw new ThermalPreparationException(result);
            return new ThermalWorldInfluence(host, lease, impactSeconds, profile);
        }

        public bool IsActive => source.IsActive;

        public bool Apply(Vector3 from, Vector3 to, double elapsedSeconds)
        {
            if (!double.IsFinite(elapsedSeconds) || elapsedSeconds <= 0) return false;
            double remaining = elapsedSeconds;
            int chunks = Math.Max(1, (int)Math.Ceiling(remaining / MaxStepSeconds));
            Vector3 current = from;
            for (int i = 0; i < chunks; i++)
            {
                double slice = Math.Min(MaxStepSeconds, remaining);
                float endT = (float)(i + 1) / chunks;
                Vector3 next = Vector3.Lerp(from, to, endT);
                var swept = new Bounds(current, Vector3.zero);
                swept.Encapsulate(next);
                swept.Expand(radius * 2f);
                host.ActivateMatter(swept);
                var result = source.Apply(new SweptInfluenceInterval(current, next, slice));
                if (result != ThermalFailure.None)
                {
                    host.LastPreparationError = "Projectile thermal influence stopped: " + result;
                    return false;
                }
                NotifyActors(current, next, slice, resetDedup: false);
                current = next;
                remaining -= slice;
            }
            return true;
        }

        public bool Contact(Collider surface, Vector3 point, Vector3 normal, Vector3 sourcePosition)
        {
            if (impactSeconds <= 0) return true;
            host.ActivateMatter(new Bounds(point, Vector3.one * (radius * 2f)));
            if (host.UsesLocalHeat)
            {
                long duration = Math.Max(1, (long)Math.Ceiling(impactSeconds * SimulationClock.TicksPerSecond));
                // Contact heat is still sampled at the original point. A visible residue is only
                // authored for upward-facing world surfaces, such as where a bolt lands in grass.
                bool ground = surface && normal.y > .55f && surface.GetComponentInParent<IElementalReactive>() == null;
                var contactProfile = profile.WithFire(ground ? profile.FireIntensity : 0, ground);
                host.LocalHeat.StampContact(sourcePosition, contactProfile, host.Simulation.Tick + duration + 1);
            }
            else if (!Apply(sourcePosition, sourcePosition, impactSeconds)) return false;
            notified.Clear();
            NotifyActors(point, point, impactSeconds, resetDedup: true);
            if (depositsHeat && surface)
            {
                var fuel = surface.GetComponentInParent<CombustibleBody>();
                if (fuel) fuel.RememberHeatContact(point, normal);
                var matter = surface.GetComponentInParent<ReactiveMatter>();
                if (matter) matter.RememberContact(point, normal);
            }
            if (host && host.SurfaceField != null)
            {
                if (depositsHeat)
                    host.SurfaceField.IgniteGrassImpact(point, Mathf.Max(radius, 1.8f));
                else
                    host.SurfaceField.StampFrost(point, Mathf.Max(radius * 0.85f, 1.4f));
            }
            return true;
        }

        private void NotifyActors(Vector3 from, Vector3 to, double seconds, bool resetDedup)
        {
            if (Math.Abs(PowerDensity) < .001 || !host.Ready) return;
            float sign = PowerDensity > 0 ? 1f : -1f;
            float deltaCelsius = sign * Mathf.Clamp((float)(seconds * 45.0), 8f, 65f);
            Vector3 segment = to - from;
            bool swept = segment.sqrMagnitude > .0001f;
            int count = targets.OverlapCapsule(from, to, radius, out var colliders, QueryTriggerInteraction.Collide);
            LayerMask walls = host.OcclusionMask;
            for (int i = 0; i < count; i++)
            {
                var collider = colliders[i];
                if (!collider) continue;
                var reactive = collider.GetComponentInParent<IElementalReactive>();
                if (reactive == null || !notified.Add(reactive) || reactive is not Component component) continue;
                Vector3 center = collider.bounds.center;
                Vector3 origin = swept
                    ? from + segment * Mathf.Clamp01(Vector3.Dot(center - from, segment) / segment.sqrMagnitude)
                    : from;
                if (Physics.Linecast(origin, collider.ClosestPoint(origin), out var wallHit, walls, QueryTriggerInteraction.Ignore) &&
                    !wallHit.collider.transform.IsChildOf(component.transform))
                    continue;
                reactive.ApplyThermal(deltaCelsius, origin);
            }
            if (resetDedup) notified.Clear();
        }

        public void Dispose()
        {
            notified.Clear();
            source.Dispose();
        }
    }
}
