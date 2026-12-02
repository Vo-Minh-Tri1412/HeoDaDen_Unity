using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    /// <summary>
    /// Delivers world influences at a point instead of along a projectile path (the "place" and "channel" cast
    /// methods). It reuses the same influence profiles as projectiles, so an element behaves identically however it
    /// is delivered; only geometry and duration differ. The owner steps it on the simulation clock.
    /// </summary>
    public sealed class PlacedInfluence : IDisposable
    {
        private readonly List<IWorldInfluence> influences = new();
        private Vector3 point, heading;
        private double remaining;
        private bool disposed;
        public Vector3 Point => point;
        public bool IsActive
        {
            get
            {
                if (disposed || remaining <= 0) return false;
                foreach (var influence in influences) if (influence.IsActive) return true;
                return false;
            }
        }

        private PlacedInfluence(Vector3 point, Vector3 heading, double seconds)
        {
            this.point = point; this.heading = heading; remaining = seconds;
        }

        /// <param name="heading">Horizontal direction from the caster; directional influences (wind) push along it.</param>
        public static PlacedInfluence Open(IReadOnlyList<WorldInfluenceProfile> profiles, Component world, LayerMask occluders,
            int actorId, long executionId, Vector3 point, Vector3 heading, float radius, double seconds)
        {
            if (profiles == null || profiles.Count == 0 || !Finite(point) || !float.IsFinite(radius) || radius <= 0 ||
                !double.IsFinite(seconds) || seconds <= 0)
                throw new ArgumentException("A placed influence needs profiles, a point, a radius and a duration.");
            heading.y = 0;
            heading = heading.sqrMagnitude > .0001f ? heading.normalized : Vector3.forward;
            var placed = new PlacedInfluence(point, heading, seconds);
            var footprint = new Bounds(point, Vector3.one * (radius * 2));
            var path = new[] { point - heading * .5f, point };
            try
            {
                for (int i = 0; i < profiles.Count; i++)
                    placed.influences.Add(profiles[i].Open(new WorldInfluenceContext(world, occluders, footprint, actorId,
                        executionId, i, seconds, path)));
            }
            catch { placed.Dispose(); throw; }
            return placed;
        }

        /// <summary>Channelled casts follow the caster's aim.</summary>
        public void MoveTo(Vector3 next, Vector3 nextHeading)
        {
            if (!Finite(next)) return;
            point = next;
            nextHeading.y = 0;
            if (nextHeading.sqrMagnitude > .0001f) heading = nextHeading.normalized;
        }

        public void Step(double seconds)
        {
            if (!IsActive || !double.IsFinite(seconds) || seconds <= 0) return;
            double slice = Math.Min(seconds, remaining);
            remaining -= slice;
            Vector3 from = point - heading * .5f;
            foreach (var influence in influences)
                if (influence.IsActive) influence.Apply(from, point, slice);
            if (remaining <= 0) Dispose();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var influence in influences)
            {
                try { influence.Dispose(); } catch (Exception error) { Debug.LogException(error); }
            }
            influences.Clear();
        }

        private static bool Finite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
    }
}
