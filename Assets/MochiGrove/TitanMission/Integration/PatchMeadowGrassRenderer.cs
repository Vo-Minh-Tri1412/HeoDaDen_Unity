using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using MochiGrove.Environment.Integration;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Integration
{
    /// <summary>GPU-instanced wind-blown grass blades ported from Patch/soil-and-grass (MIT).</summary>
    public sealed class PatchMeadowGrassRenderer : MonoBehaviour
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct GrassInstance
        {
            public Vector3 pos;
            public float yaw;
            public float height;
            public float width;
            public float phase;
            public float colorVar;
            public float patchWeight;
        }

        private const int InstanceStride = 36;
        private const float PatchRadius = 110f;
        private const float InnerDenseRadius = 24f;
        private const float MidRadius = 56f;
        private const float CellSize = 2.2f;
        private const float RebuildMoveThreshold = 3.5f;

        [SerializeField] private Mesh grassMesh;
        [SerializeField] private Material grassMaterial;
        [SerializeField] private Mesh flowerMesh;
        [SerializeField] private Material flowerMaterial;

        private TitanV004Field field;
        private EnvironmentWorldHost environment;
        private Transform focus;
        private GraphicsQualityPreset quality = GraphicsQualityPreset.Medium;

        private Mesh activeGrassMesh;
        private bool ownsFallbackMesh;
        private GraphicsBuffer instanceBuffer;
        private GraphicsBuffer flowerBuffer;
        private MaterialPropertyBlock propertyBlock;
        private MaterialPropertyBlock flowerPropertyBlock;
        private GrassInstance[] staging;
        private GrassInstance[] flowerStaging;
        private readonly List<GrassInstance> scratch = new();
        private readonly List<GrassInstance> flowerScratch = new();
        private readonly Collider[] obstacleHits = new Collider[16];
        private Vector3 lastRebuildFocus = new(float.NaN, 0f, float.NaN);
        private int lastReadyCells = -1;
        private int activeCount;
        private int activeFlowerCount;
        private bool bound;

        public void ConfigureMaterial(Material material) => grassMaterial = material;

        public void ConfigureAssets(Mesh grass, Material grassMat, Mesh flower, Material flowerMat)
        {
            grassMesh = grass;
            grassMaterial = grassMat;
            flowerMesh = flower;
            flowerMaterial = flowerMat;
        }

        public void Bind(TitanV004Field worldField, EnvironmentWorldHost envHost, Transform target, GraphicsQualityPreset preset)
        {
            Close();
            if (!grassMaterial || !worldField || !envHost || !target) return;
            field = worldField;
            environment = envHost;
            focus = target;
            quality = preset;

            int cap = BudgetForQuality(preset);
            int flowerCap = Mathf.Max(256, cap / 6);
            if (grassMesh)
            {
                activeGrassMesh = grassMesh;
                ownsFallbackMesh = false;
            }
            else
            {
                activeGrassMesh = BuildClumpMesh(3, 4);
                ownsFallbackMesh = true;
            }

            instanceBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, cap, InstanceStride);
            staging = new GrassInstance[cap];
            propertyBlock = new MaterialPropertyBlock();
            propertyBlock.SetBuffer("_Instances", instanceBuffer);

            if (flowerMesh && flowerMaterial)
            {
                flowerBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, flowerCap, InstanceStride);
                flowerStaging = new GrassInstance[flowerCap];
                flowerPropertyBlock = new MaterialPropertyBlock();
                flowerPropertyBlock.SetBuffer("_Instances", flowerBuffer);
            }

            lastRebuildFocus = new Vector3(float.NaN, 0f, float.NaN);
            lastReadyCells = -1;
            activeCount = 0;
            activeFlowerCount = 0;
            bound = true;
            RebuildIfNeeded(force: true);
        }

        public static int BudgetForQuality(GraphicsQualityPreset preset) => preset switch
        {
            GraphicsQualityPreset.Low => 5000,
            GraphicsQualityPreset.High => 16000,
            _ => 10000
        };

        public static Mesh BuildClumpMesh(int bladesPerClump = 3, int segments = 4)
        {
            bladesPerClump = Mathf.Clamp(bladesPerClump, 1, 6);
            segments = Mathf.Max(2, segments);
            var mesh = new Mesh { name = "PatchGrassClump" };
            int vertsPerBlade = (segments + 1) * 2;
            int trisPerBlade = segments * 6;
            var verts = new Vector3[bladesPerClump * vertsPerBlade];
            var normals = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            var indices = new int[bladesPerClump * trisPerBlade];

            for (int b = 0; b < bladesPerClump; b++)
            {
                float bladeNorm = bladesPerClump > 1 ? (float)b / (bladesPerClump - 1) : 0f;
                float relAngle = b * 2.0943951f + ((b & 1) == 0 ? 0.18f : -0.14f);
                float relCos = Mathf.Cos(relAngle);
                float relSin = Mathf.Sin(relAngle);
                float hMul = b == 0 ? 0.80f : (b == 1 ? 1.0f : 1.15f);
                float spreadR = b == 0 ? 0.045f : (b == 1 ? 0.075f : 0.062f);
                var rootOffset = new Vector2(relCos * spreadR, relSin * spreadR);
                var normalData = new Vector3(relCos, relSin, hMul);
                int vBase = b * vertsPerBlade;
                int iBase = b * trisPerBlade;

                for (int j = 0; j <= segments; j++)
                {
                    float t = (float)j / segments;
                    verts[vBase + j * 2] = new Vector3(-0.5f, t, bladeNorm);
                    verts[vBase + j * 2 + 1] = new Vector3(0.5f, t, bladeNorm);
                    normals[vBase + j * 2] = normalData;
                    normals[vBase + j * 2 + 1] = normalData;
                    uvs[vBase + j * 2] = rootOffset;
                    uvs[vBase + j * 2 + 1] = rootOffset;
                    if (j < segments)
                    {
                        int a = vBase + j * 2;
                        int idx = iBase + j * 6;
                        indices[idx] = a;
                        indices[idx + 1] = a + 1;
                        indices[idx + 2] = a + 3;
                        indices[idx + 3] = a;
                        indices[idx + 4] = a + 3;
                        indices[idx + 5] = a + 2;
                    }
                }
            }

            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.SetIndices(indices, MeshTopology.Triangles, 0);
            mesh.bounds = new Bounds(new Vector3(0f, 0.5f, 0f), new Vector3(1.2f, 1.2f, 1.2f));
            return mesh;
        }

        public static Mesh BuildBladeMesh(int segments = 5)
        {
            segments = Mathf.Max(2, segments);
            var mesh = new Mesh { name = "PatchGrassBlade" };
            int vertCount = (segments + 1) * 2;
            var verts = new Vector3[vertCount];
            var normals = new Vector3[vertCount];
            var indices = new int[segments * 6];

            for (int j = 0; j <= segments; j++)
            {
                float t = (float)j / segments;
                verts[j * 2] = new Vector3(-0.5f, t, 0f);
                verts[j * 2 + 1] = new Vector3(0.5f, t, 0f);
                normals[j * 2] = Vector3.forward;
                normals[j * 2 + 1] = Vector3.forward;
                if (j < segments)
                {
                    int a = j * 2;
                    int b = j * 6;
                    indices[b] = a;
                    indices[b + 1] = a + 1;
                    indices[b + 2] = a + 3;
                    indices[b + 3] = a;
                    indices[b + 4] = a + 3;
                    indices[b + 5] = a + 2;
                }
            }

            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.SetIndices(indices, MeshTopology.Triangles, 0);
            mesh.bounds = new Bounds(new Vector3(0f, 0.5f, 0f), new Vector3(1f, 1f, 1f));
            return mesh;
        }

        private void LateUpdate()
        {
            if (!bound || !focus || !grassMaterial || !activeGrassMesh || instanceBuffer == null) return;
            RebuildIfNeeded(force: false);
            if (activeCount <= 0 && activeFlowerCount <= 0) return;

            var bounds = new Bounds(focus.position, new Vector3(PatchRadius * 2f + 8f, 140f, PatchRadius * 2f + 8f));
            if (activeCount > 0)
            {
                var rp = new RenderParams(grassMaterial)
                {
                    worldBounds = bounds,
                    matProps = propertyBlock,
                    shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = false,
                    layer = gameObject.layer
                };
                Graphics.RenderMeshPrimitives(rp, activeGrassMesh, 0, activeCount);
            }

            if (activeFlowerCount > 0 && flowerMesh && flowerMaterial && flowerBuffer != null)
            {
                var fp = new RenderParams(flowerMaterial)
                {
                    worldBounds = bounds,
                    matProps = flowerPropertyBlock,
                    shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = false,
                    layer = gameObject.layer
                };
                Graphics.RenderMeshPrimitives(fp, flowerMesh, 0, activeFlowerCount);
            }
        }

        private void RebuildIfNeeded(bool force)
        {
            Vector3 center = focus.position;
            int readyCells = field.World.ActiveCellCount;
            if (!force && readyCells == lastReadyCells && !float.IsNaN(lastRebuildFocus.x))
            {
                float dx = center.x - lastRebuildFocus.x;
                float dz = center.z - lastRebuildFocus.z;
                if (dx * dx + dz * dz < RebuildMoveThreshold * RebuildMoveThreshold) return;
            }

            lastRebuildFocus = center;
            lastReadyCells = readyCells;

            int cap = staging.Length;
            int flowerCap = flowerStaging != null ? flowerStaging.Length : 0;
            int innerTufts = quality switch
            {
                GraphicsQualityPreset.Low => 2,
                GraphicsQualityPreset.High => 6,
                _ => 4
            };
            int midTufts = quality switch
            {
                GraphicsQualityPreset.Low => 1,
                GraphicsQualityPreset.High => 3,
                _ => 2
            };
            int farTufts = quality switch
            {
                GraphicsQualityPreset.Low => 1,
                GraphicsQualityPreset.High => 2,
                _ => 1
            };

            int minGx = Mathf.FloorToInt((center.x - PatchRadius) / CellSize);
            int maxGx = Mathf.CeilToInt((center.x + PatchRadius) / CellSize);
            int minGz = Mathf.FloorToInt((center.z - PatchRadius) / CellSize);
            int maxGz = Mathf.CeilToInt((center.z + PatchRadius) / CellSize);

            scratch.Clear();
            flowerScratch.Clear();
            float rSq = PatchRadius * PatchRadius;
            float innerSq = InnerDenseRadius * InnerDenseRadius;
            float midSq = MidRadius * MidRadius;

            for (int gz = minGz; gz <= maxGz && scratch.Count < cap; gz++)
            {
                for (int gx = minGx; gx <= maxGx && scratch.Count < cap; gx++)
                {
                    float cellCx = (gx + 0.5f) * CellSize;
                    float cellCz = (gz + 0.5f) * CellSize;
                    float ddx = cellCx - center.x;
                    float ddz = cellCz - center.z;
                    float distSq = ddx * ddx + ddz * ddz;
                    if (distSq > rSq) continue;

                    Vector3 probe = new Vector3(cellCx, center.y, cellCz);
                    if (!field.TrySurface(probe, out var cellHit)) continue;
                    if (!cellHit.collider || !cellHit.collider.TryGetComponent<TerrainCollider>(out _)) continue;
                    if (cellHit.normal.y < 0.56f || field.InWetChannel(cellHit.point) || field.IsOverRoadOrTrail(cellHit.point)) continue;
                    if (!environment.TrySampleBiomeGrassWeights(cellHit.point, out float grassW, out float snowW)) continue;
                    if (grassW < 0.30f || snowW > 0.10f) continue;

                    // Ported Infinigen grass.py + plain.gin / forest.gin placement_mask (scale=0.10, select_thresh=0.28..0.48, taper_scale=True).
                    float plainFactor = Mathf.SmoothStep(0.15f, 0.55f, grassW);
                    var grassMask = new InfinigenMaskParams(
                        scale: 0.10f,
                        selectThresh: Mathf.Lerp(0.48f, 0.28f, plainFactor),
                        normalThresh: 0.56f,
                        normalThreshHigh: 1.05f,
                        seedOffset: 101,
                        taperScale: true);
                    if (!InfinigenPlacementMask.Evaluate(cellHit.point, cellHit.normal.y, grassMask, out float taperScalar))
                        continue;

                    float biomeScale = Mathf.Lerp(0.55f, 1.0f, Mathf.SmoothStep(0.24f, 0.72f, grassW)) * Mathf.Clamp01(1f - snowW * 5.0f);
                    if (biomeScale <= 0.05f) continue;

                    uint cellHash = HashCell(gx, gz);
                    float patchNoise = 0.5f + 0.5f * Mathf.Sin(cellCx * 0.17f + Mathf.Cos(cellCz * 0.13f));
                    float taperHeightMul = Mathf.Lerp(0.42f, 1.15f, taperScalar);

                    int tuftsInCell = distSq <= innerSq ? innerTufts : (distSq <= midSq ? midTufts : farTufts);
                    float farWidthMul = distSq > midSq ? 1.32f : 1.0f;
                    float invNy = 1f / Mathf.Max(cellHit.normal.y, 0.45f);

                    for (int k = 0; k < tuftsInCell && scratch.Count < cap; k++)
                    {
                        uint h = HashCell(gx * 73856093 ^ (k * 1664525), gz * 19349663 ^ (k * 1013904223));
                        float jx = (HashFloat(h ^ 0xA24BAED5u) - 0.5f) * CellSize;
                        float jz = (HashFloat(h ^ 0x61C88647u) - 0.5f) * CellSize;
                        float dy = Mathf.Clamp(-(cellHit.normal.x * jx + cellHit.normal.z * jz) * invNy, -1.25f, 1.25f);
                        var tuftPos = new Vector3(cellCx + jx, cellHit.point.y + dy - 0.02f, cellCz + jz);
                        if (HasBlockingObstacleAt(tuftPos)) continue;

                        scratch.Add(new GrassInstance
                        {
                            pos = tuftPos,
                            yaw = HashFloat(h ^ 0x517CC1B7u) * Mathf.PI * 2f,
                            height = Mathf.Lerp(0.75f, 1.32f, HashFloat(h ^ 0x27D4EB2Fu)) * biomeScale * taperHeightMul,
                            width = Mathf.Lerp(0.82f, 1.24f, HashFloat(h ^ 0x165667B1u)) * Mathf.Lerp(0.75f, 1f, biomeScale) * farWidthMul,
                            phase = HashFloat(h ^ 0x85EBCA6Bu) * Mathf.PI * 2f,
                            colorVar = HashFloat(h ^ 0xC2B2AE35u),
                            patchWeight = patchNoise
                        });
                    }

                    // Scatter wildflowers using Infinigen flowerplant.py placement_mask (scale=0.025, select_thresh=0.58, taper_scale=True).
                    var flowerMask = new InfinigenMaskParams(scale: 0.025f, selectThresh: 0.58f, normalThresh: 0.56f, seedOffset: 211, taperScale: true);
                    if (flowerCap > 0 && flowerScratch.Count < flowerCap && distSq <= midSq &&
                        grassW >= 0.42f && snowW <= 0.08f &&
                        InfinigenPlacementMask.Evaluate(cellHit.point, cellHit.normal.y, flowerMask, out float flowerTaper) &&
                        HashFloat(cellHash ^ 0x45D9F3Bu) < 0.35f)
                    {
                        uint fh = HashCell(gx * 1597334677, unchecked(gz * (int)3812015801u));
                        float fx = (HashFloat(fh ^ 0xA24BAED5u) - 0.5f) * CellSize;
                        float fz = (HashFloat(fh ^ 0x61C88647u) - 0.5f) * CellSize;
                        float fdy = Mathf.Clamp(-(cellHit.normal.x * fx + cellHit.normal.z * fz) * invNy, -0.55f, 0.55f);
                        var flowerPos = new Vector3(cellCx + fx, cellHit.point.y + fdy - 0.02f, cellCz + fz);
                        if (HasBlockingObstacleAt(flowerPos)) continue;

                        flowerScratch.Add(new GrassInstance
                        {
                            pos = flowerPos,
                            yaw = HashFloat(fh ^ 0x517CC1B7u) * Mathf.PI * 2f,
                            height = Mathf.Lerp(0.78f, 1.22f, HashFloat(fh ^ 0x27D4EB2Fu)) * biomeScale * Mathf.Lerp(0.60f, 1.15f, flowerTaper),
                            width = Mathf.Lerp(0.85f, 1.18f, HashFloat(fh ^ 0x165667B1u)),
                            phase = HashFloat(fh ^ 0x85EBCA6Bu) * Mathf.PI * 2f,
                            colorVar = HashFloat(fh ^ 0xC2B2AE35u),
                            patchWeight = patchNoise
                        });
                    }
                }
            }

            activeCount = Mathf.Min(scratch.Count, cap);
            if (activeCount > 0)
            {
                scratch.CopyTo(0, staging, 0, activeCount);
                instanceBuffer.SetData(staging, 0, 0, activeCount);
            }

            activeFlowerCount = flowerCap > 0 ? Mathf.Min(flowerScratch.Count, flowerCap) : 0;
            if (activeFlowerCount > 0 && flowerBuffer != null)
            {
                flowerScratch.CopyTo(0, flowerStaging, 0, activeFlowerCount);
                flowerBuffer.SetData(flowerStaging, 0, 0, activeFlowerCount);
            }
        }

        private bool HasBlockingObstacleAt(Vector3 tuftPos)
        {
            int hitCount = Physics.OverlapSphereNonAlloc(
                tuftPos + Vector3.up * 0.55f, 1.05f, obstacleHits, 1 << 0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                var c = obstacleHits[i];
                if (c && !c.TryGetComponent<TerrainCollider>(out _))
                    return true;
            }
            return false;
        }

        internal static uint HashCell(int x, int z)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)z * 668265263u + 1442695041u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }

        internal static float HashFloat(uint h)
        {
            unchecked
            {
                h ^= h >> 16;
                h *= 0x7feb352du;
                h ^= h >> 15;
                h *= 0x846ca68bu;
                h ^= h >> 16;
                return (h & 0x00FFFFFFu) / 16777216f;
            }
        }

        public void Close()
        {
            bound = false;
            activeCount = 0;
            activeFlowerCount = 0;
            instanceBuffer?.Dispose();
            instanceBuffer = null;
            flowerBuffer?.Dispose();
            flowerBuffer = null;
            if (activeGrassMesh && ownsFallbackMesh)
            {
                if (Application.isPlaying) Object.Destroy(activeGrassMesh);
                else Object.DestroyImmediate(activeGrassMesh);
            }
            activeGrassMesh = null;
            ownsFallbackMesh = false;
            staging = null;
            flowerStaging = null;
            scratch.Clear();
            flowerScratch.Clear();
            field = null;
            environment = null;
            focus = null;
        }

        private void OnDisable() => Close();
    }
}
