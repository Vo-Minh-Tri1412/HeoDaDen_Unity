using System;
using UnityEngine;

namespace MochiGrove.Environment.Runtime
{
    // Integrates m3 * spatial falloff; callers multiply by signed W/m3 and exposure seconds.
    public static class ThermalVolumeIntegrator
    {
        private const float Gauss = 0.5773502691896258f;
        public static double WeightedVolume(ThermalVolume matter, Vector3 source, float radius, float exponent,
            int refinement, IEnvironmentExposure geometry, EnvironmentKey target)
        {
            if (matter.CubicMetres <= 0 || !ThermalVolume.Finite(source) || !float.IsFinite(radius) || radius <= 0 ||
                !float.IsFinite(exponent) || exponent < 0 || refinement < 0 || refinement > 5 || geometry == null)
                throw new ArgumentException("Invalid influence integration geometry.");
            Vector3 minimum = Vector3.Max(matter.Bounds.min, source - Vector3.one * radius);
            Vector3 maximum = Vector3.Min(matter.Bounds.max, source + Vector3.one * radius);
            if (maximum.x <= minimum.x || maximum.y <= minimum.y || maximum.z <= minimum.z) return 0;
            return Integrate(new Bounds((minimum + maximum) * 0.5f, maximum - minimum), matter, source, radius, exponent, refinement, geometry, target, null, null);
        }
        private static double Integrate(Bounds bounds, ThermalVolume matter, Vector3 source, float radius, float exponent,
            int remaining, IEnvironmentExposure geometry, EnvironmentKey target, bool? knownExposure, ThermalQuadrature? inherited)
        {
            Vector3 distance = source - bounds.center;
            var outside = new Vector3(Mathf.Max(0, Mathf.Abs(distance.x) - bounds.extents.x), Mathf.Max(0, Mathf.Abs(distance.y) - bounds.extents.y), Mathf.Max(0, Mathf.Abs(distance.z) - bounds.extents.z));
            if (outside.sqrMagnitude >= radius * radius) return 0;
            // Every point in this finite refinement tree lies inside this Gauss envelope.
            // Proofs may use it without including cell-boundary corners that are never sampled.
            var envelope = bounds; envelope.extents = bounds.extents * (1 - (1 - Gauss) / (1 << remaining));
            if (!knownExposure.HasValue && geometry is IUniformEnvironmentExposure uniform && uniform.TryUniformExposure(source, envelope, target, out bool exposed)) knownExposure = exposed;
            if (knownExposure == false) return 0;
            var coarse = inherited ?? Quadrature(bounds, matter, source, radius, exponent, geometry, target, knownExposure == true);
            if (remaining == 0) return coarse.Value;
            Vector3 half = bounds.extents * 0.5f;
            Span<ThermalQuadrature> children = stackalloc ThermalQuadrature[8];
            double fine = 0; int fineHits = 0;
            for (int i = 0; i < 8; ++i)
            {
                var child = new Bounds(bounds.center + Corner(i, half), bounds.extents);
                children[i] = Quadrature(child, matter, source, radius, exponent, geometry, target, knownExposure == true);
                fine += children[i].Value; fineHits += children[i].GeometricHits;
            }
            // Geometry can be discontinuous. Empty geometric quadrature is refined to detect grazing.
            if ((coarse.GeometricHits > 0 || fineHits > 0) && Math.Abs(coarse.Value - fine) <= Math.Max(1e-9, Math.Abs(fine) * 0.015)) return fine;
            if (remaining == 1) return fine;
            double result = 0;
            for (int i = 0; i < 8; ++i) result += Integrate(new Bounds(bounds.center + Corner(i, half), bounds.extents), matter, source, radius, exponent, remaining - 1, geometry, target, knownExposure, children[i]);
            return result;
        }
        private static ThermalQuadrature Quadrature(Bounds bounds, ThermalVolume matter, Vector3 source, float radius, float exponent,
            IEnvironmentExposure geometry, EnvironmentKey target, bool unoccluded)
        {
            int geometricHits = 0; double sum = 0;
            bool boxContainsRegion = matter.Kind == ThermalVolumeKind.Box && matter.Rotation.Equals(Quaternion.identity);
            var centre = bounds.center; var spread = bounds.extents * Gauss;
            for (int i = 0; i < 8; ++i)
            {
                Vector3 point = centre + Corner(i, spread);
                float distance = Vector3.Distance(source, point);
                if (distance > radius || (!boxContainsRegion && !matter.Contains(point))) continue;
                ++geometricHits;
                if (unoccluded || geometry.Exposed(source, point, target)) sum += exponent == 0 ? 1 : exponent == 1 ? Math.Max(0, 1 - distance / radius) : Math.Pow(Math.Max(0, 1 - distance / radius), exponent);
            }
            return new ThermalQuadrature(sum * bounds.size.x * bounds.size.y * bounds.size.z / 8, geometricHits);
        }
        private static Vector3 Corner(int i, Vector3 half) => new Vector3((i & 1) == 0 ? -half.x : half.x, (i & 2) == 0 ? -half.y : half.y, (i & 4) == 0 ? -half.z : half.z);
    }
}
