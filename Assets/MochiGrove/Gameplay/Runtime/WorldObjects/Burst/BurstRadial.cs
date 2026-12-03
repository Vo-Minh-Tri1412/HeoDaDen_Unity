using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects.Burst
{
    /// <summary>Deterministic narrow phase over a complete spatial read, shared by point impulses and matter.</summary>
    public static class BurstRadial
    {
        public static AbilityFailure Collect(in SubjectRef caster, Vector3 origin, float radius, float exponent,
            IReadOnlyList<BurstContact> contacts, bool geometryReady, bool saturated, List<BurstHit> destination)
        {
            if (!geometryReady) return AbilityFailure.InvalidTrajectory;
            if (saturated) return AbilityFailure.CapacityReached;
            if (!Finite(origin) || !(radius is > 0 and <= 20) || !(exponent is >= 0.25f and <= 4))
                return AbilityFailure.InvalidRequest;

            var best = new SortedDictionary<string, (BurstHit Hit, float SurfaceDistance)>(StringComparer.Ordinal);
            foreach (var sample in contacts)
            {
                if (!sample.Eligible || !sample.Exposed || (sample.AttachedTo.HasValue && sample.AttachedTo.Value.Equals(caster)))
                    continue;
                if (string.IsNullOrWhiteSpace(sample.TargetId) || !Finite(sample.Point) || !Finite(sample.SurfaceOffset))
                    return AbilityFailure.InvalidRequest;
                var offset = sample.Point - origin;
                float distance = offset.magnitude;
                if (distance >= radius) continue;
                Vector3 radial = distance > 0 ? offset : sample.SurfaceOffset;
                float radialLength = distance > 0 ? distance : radial.magnitude;
                Vector3 direction = radialLength > 0 ? radial / radialLength : Vector3.zero;
                float weight = Mathf.Pow(1f - distance / radius, exponent);
                var hit = new BurstHit(sample.TargetId, distance, weight, sample.Point, direction);
                if (!best.TryGetValue(sample.TargetId, out var previous) ||
                    Compare(hit, radialLength, previous.Hit, previous.SurfaceDistance) < 0)
                    best[sample.TargetId] = (hit, radialLength);
            }
            foreach (var entry in best.Values) destination.Add(entry.Hit);
            return AbilityFailure.None;
        }

        public static Bounds Footprint(Vector3 origin, float radius) =>
            new Bounds(origin, Vector3.one * (radius * 2));

        private static int Compare(in BurstHit left, float leftSurface, in BurstHit right, float rightSurface)
        {
            int order = left.Distance.CompareTo(right.Distance);
            if (order == 0) order = leftSurface.CompareTo(rightSurface);
            if (order == 0) order = CompareVector(left.Point, right.Point);
            if (order == 0) order = CompareVector(left.Direction, right.Direction);
            return order;
        }

        private static int CompareVector(Vector3 left, Vector3 right)
        {
            int order = left.x.CompareTo(right.x);
            if (order == 0) order = left.y.CompareTo(right.y);
            if (order == 0) order = left.z.CompareTo(right.z);
            return order;
        }

        private static bool Finite(Vector3 point) =>
            float.IsFinite(point.x) && float.IsFinite(point.y) && float.IsFinite(point.z);
    }
}
