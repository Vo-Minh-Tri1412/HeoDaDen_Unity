using System;
using UnityEngine;

namespace MochiGrove.Environment.Runtime.Burst
{
    public static class BurstRingGeometry
    {
        // canPlaceArc checks the full swept section against support, occupied space and cell readiness.
        public static bool TryBuild(in BurstRingSpec spec, float occupantRadius, double materialBudget,
            Func<Vector3, (bool Supported, Vector3 Point, Vector3 Normal)> sampleGround,
            Func<BurstRingArc, bool> canPlaceArc, out BurstRingArc[] result)
        {
            result = null;
            if (!Valid(spec) || !double.IsFinite(materialBudget) || materialBudget < Volume(spec) ||
                !float.IsFinite(occupantRadius) || occupantRadius < 0 ||
                occupantRadius >= spec.Radius - spec.Thickness * 0.5f)
                return false;

            Vector3 up = spec.Up.normalized;
            Vector3 axis = Vector3.ProjectOnPlane(Vector3.right, up).normalized;
            if (axis == Vector3.zero) axis = Vector3.ProjectOnPlane(Vector3.forward, up).normalized;
            Vector3 cross = Vector3.Cross(up, axis);
            int count = Count(spec);
            var radial = new Vector3[count];
            var points = new Vector3[count];
            float minimumCos = Mathf.Cos(spec.MaximumSlope * Mathf.Deg2Rad);
            for (int i = 0; i < count; i++)
            {
                double angle = 2 * Math.PI * i / count;
                radial[i] = axis * (float)Math.Cos(angle) + cross * (float)Math.Sin(angle);
                Vector3 projected = spec.Centre + radial[i] * spec.Radius;
                var ground = sampleGround(projected);
                if (!ground.Supported || !ThermalVolume.Finite(ground.Point) || !ThermalVolume.Finite(ground.Normal) ||
                    ground.Normal == Vector3.zero || Vector3.Dot(ground.Normal.normalized, up) < minimumCos ||
                    Vector3.ProjectOnPlane(ground.Point - projected, up).sqrMagnitude > 0.000001f)
                    return false;
                points[i] = ground.Point;
            }
            var arcs = new BurstRingArc[count];
            float maximumRise = Mathf.Tan(spec.MaximumSlope * Mathf.Deg2Rad);
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                var edge = points[next] - points[i];
                if (Mathf.Abs(Vector3.Dot(edge, up)) > maximumRise * Vector3.ProjectOnPlane(edge, up).magnitude)
                    return false;
                var arc = new BurstRingArc(i, count, points[i], points[next], spec.Centre, up, radial[i],
                    radial[next], spec.Radius, spec.Thickness, spec.Height);
                if (!canPlaceArc(arc)) return false;
                arcs[i] = arc;
            }
            result = arcs;
            return true;
        }

        public static double Volume(in BurstRingSpec spec) => 2 * Math.PI * spec.Radius * spec.Thickness * spec.Height;

        internal static int Count(in BurstRingSpec spec) =>
            (int)Math.Ceiling(2 * Math.PI * spec.Radius / spec.MaximumArcLength);

        internal static bool Valid(in BurstRingSpec spec) =>
            !string.IsNullOrWhiteSpace(spec.Id) && !string.IsNullOrWhiteSpace(spec.MaterialId) &&
            !string.IsNullOrWhiteSpace(spec.RegionId) && ThermalVolume.Finite(spec.Centre) &&
            ThermalVolume.Finite(spec.Up) && spec.Up != Vector3.zero && spec.Radius is >= 0.25f and <= 20 &&
            spec.Thickness is >= 0.15f and <= 1 && spec.Height is >= 0.3f and <= 4 &&
            spec.MaximumArcLength is >= 0.5f and <= 3 && spec.MaximumSlope is >= 0 and <= 60 && Count(spec) <= 32;
    }
}
