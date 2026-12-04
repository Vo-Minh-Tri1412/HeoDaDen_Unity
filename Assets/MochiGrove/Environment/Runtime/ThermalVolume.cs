using System;
using UnityEngine;

namespace MochiGrove.Environment.Runtime
{
    public readonly struct ThermalVolume
    {
        public ThermalVolumeKind Kind { get; }
        public Vector3 Centre { get; }
        public Quaternion Rotation { get; }
        public Vector3 HalfSize { get; }
        public float Radius { get; }
        public float HalfSegment { get; }
        public double CubicMetres { get; }
        public Bounds Bounds { get; }
        private readonly Quaternion inverseRotation;
        private ThermalVolume(ThermalVolumeKind kind, Vector3 centre, Quaternion rotation, Vector3 half, float radius, float segment)
        {
            if (!Finite(centre) || !Finite(half) || !float.IsFinite(radius) || !float.IsFinite(segment) ||
                !float.IsFinite(Quaternion.Dot(rotation, rotation)) || Math.Abs(Quaternion.Dot(rotation, rotation) - 1) > 0.001 ||
                (kind == ThermalVolumeKind.Box ? half.x <= 0 || half.y <= 0 || half.z <= 0 : radius <= 0 || segment < 0))
                throw new ArgumentException("Invalid thermal proxy geometry.");
            Kind = kind; Centre = centre; Rotation = rotation; HalfSize = half; Radius = radius; HalfSegment = segment;
            inverseRotation = Quaternion.Inverse(rotation);
            CubicMetres = kind == ThermalVolumeKind.Box ? 8.0 * half.x * half.y * half.z : kind == ThermalVolumeKind.Sphere ? 4.0 / 3 * Math.PI * radius * radius * radius :
                Math.PI * radius * radius * (segment * 2) + 4.0 / 3 * Math.PI * radius * radius * radius;
            Vector3 extents;
            if (kind == ThermalVolumeKind.Box)
            { var x = rotation * Vector3.right * half.x; var y = rotation * Vector3.up * half.y; var z = rotation * Vector3.forward * half.z; extents = Abs(x) + Abs(y) + Abs(z); }
            else if (kind == ThermalVolumeKind.Capsule) extents = Abs(rotation * Vector3.up * segment) + Vector3.one * radius;
            else extents = Vector3.one * radius;
            Bounds = new Bounds(centre, extents * 2);
        }
        public static ThermalVolume Box(Vector3 centre, Vector3 halfSize, Quaternion rotation) => new ThermalVolume(ThermalVolumeKind.Box, centre, rotation, halfSize, 0, 0);
        public static ThermalVolume Sphere(Vector3 centre, float radius) => new ThermalVolume(ThermalVolumeKind.Sphere, centre, Quaternion.identity, Vector3.one * radius, radius, 0);
        public static ThermalVolume Capsule(Vector3 centre, Quaternion rotation, float radius, float halfSegment) => new ThermalVolume(ThermalVolumeKind.Capsule, centre, rotation, Vector3.zero, radius, halfSegment);
        public Vector3 ClosestPoint(Vector3 point)
        {
            Vector3 local = inverseRotation * (point - Centre);
            if (Kind == ThermalVolumeKind.Box)
                return Centre + Rotation * new Vector3(Mathf.Clamp(local.x, -HalfSize.x, HalfSize.x),
                    Mathf.Clamp(local.y, -HalfSize.y, HalfSize.y), Mathf.Clamp(local.z, -HalfSize.z, HalfSize.z));
            var axis = Kind == ThermalVolumeKind.Capsule
                ? Vector3.up * Mathf.Clamp(local.y, -HalfSegment, HalfSegment) : Vector3.zero;
            return Centre + Rotation * (axis + Vector3.ClampMagnitude(local - axis, Radius));
        }

        public bool Contains(Vector3 point)
        {
            Vector3 p = inverseRotation * (point - Centre);
            if (Kind == ThermalVolumeKind.Box) return Math.Abs(p.x) <= HalfSize.x && Math.Abs(p.y) <= HalfSize.y && Math.Abs(p.z) <= HalfSize.z;
            if (Kind == ThermalVolumeKind.Capsule) p.y -= Mathf.Clamp(p.y, -HalfSegment, HalfSegment);
            return p.sqrMagnitude <= Radius * Radius;
        }
        public float DistanceSquared(Vector3 point)
        {
            Vector3 p = inverseRotation * (point - Centre);
            if (Kind == ThermalVolumeKind.Box)
            { p = new Vector3(Mathf.Max(0, Mathf.Abs(p.x) - HalfSize.x), Mathf.Max(0, Mathf.Abs(p.y) - HalfSize.y), Mathf.Max(0, Mathf.Abs(p.z) - HalfSize.z)); return p.sqrMagnitude; }
            if (Kind == ThermalVolumeKind.Capsule) p.y -= Mathf.Clamp(p.y, -HalfSegment, HalfSegment);
            float distance = Mathf.Max(0, p.magnitude - Radius); return distance * distance;
        }
        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        public static bool Finite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
    }
}
