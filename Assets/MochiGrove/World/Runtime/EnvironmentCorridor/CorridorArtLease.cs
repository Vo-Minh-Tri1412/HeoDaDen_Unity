using System;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace MochiGrove.World.Runtime.EnvironmentCorridor
{
    internal sealed class CorridorArtLease
    {
        internal readonly struct SurfaceEntry
        {
            internal readonly MeshCollider Collider;
            internal readonly Bounds Bounds;

            internal SurfaceEntry(MeshCollider collider, Bounds bounds)
            {
                Collider = collider;
                Bounds = bounds;
            }
        }

        internal readonly struct TriXZ
        {
            private readonly float ax, az, bx, bz, cx, cz;
            private readonly float minX, maxX, minZ, maxZ;

            internal TriXZ(Vector3 a, Vector3 b, Vector3 c)
            {
                ax = a.x; az = a.z;
                bx = b.x; bz = b.z;
                cx = c.x; cz = c.z;
                minX = Mathf.Min(ax, Mathf.Min(bx, cx));
                maxX = Mathf.Max(ax, Mathf.Max(bx, cx));
                minZ = Mathf.Min(az, Mathf.Min(bz, cz));
                maxZ = Mathf.Max(az, Mathf.Max(bz, cz));
            }

            internal bool ContainsOrNear(float px, float pz, float margin, float marginSq)
            {
                if (px < minX - margin || px > maxX + margin || pz < minZ - margin || pz > maxZ + margin)
                    return false;
                float d1 = (px - bx) * (az - bz) - (ax - bx) * (pz - bz);
                float d2 = (px - cx) * (bz - cz) - (bx - cx) * (pz - cz);
                float d3 = (px - ax) * (cz - az) - (cx - ax) * (pz - az);
                bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
                bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
                if (!(hasNeg && hasPos)) return true;
                return DistSqToSeg(px, pz, ax, az, bx, bz) <= marginSq ||
                       DistSqToSeg(px, pz, bx, bz, cx, cz) <= marginSq ||
                       DistSqToSeg(px, pz, cx, cz, ax, az) <= marginSq;
            }

            private static float DistSqToSeg(float px, float pz, float x0, float z0, float x1, float z1)
            {
                float dx = x1 - x0, dz = z1 - z0;
                float lenSq = dx * dx + dz * dz;
                float t = lenSq > 1e-6f ? Mathf.Clamp01(((px - x0) * dx + (pz - z0) * dz) / lenSq) : 0f;
                float qx = x0 + dx * t - px;
                float qz = z0 + dz * t - pz;
                return qx * qx + qz * qz;
            }
        }

        internal readonly struct ExcludedSurface
        {
            internal readonly Bounds Bounds;
            internal readonly TriXZ[] Triangles;

            internal ExcludedSurface(Bounds bounds, TriXZ[] triangles)
            {
                Bounds = bounds;
                Triangles = triangles;
            }
        }

        internal readonly AsyncOperationHandle<GameObject> Handle;
        internal GameObject Instance;
        internal SurfaceEntry[] Surfaces = Array.Empty<SurfaceEntry>();
        internal ExcludedSurface[] NoGrassSurfaces = Array.Empty<ExcludedSurface>();

        internal CorridorArtLease(AsyncOperationHandle<GameObject> handle) => Handle = handle;
    }
}
