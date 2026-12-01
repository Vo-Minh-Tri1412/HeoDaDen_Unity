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
    /// <summary>
    /// GPU-instanced renderer for Infinigen's micro ground-cover layers (pebbles, ground leaves, twigs, pine needles; BSD 3-Clause),
    /// using color-coded geometric proxies so distribution patterns can be inspected cleanly without art overhead.
    /// </summary>
    public sealed class InfinigenGroundScatterRenderer : MonoBehaviour
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct ProxyInstance
        {
            public Vector3 pos;
            public float yaw;
            public float scaleXZ;
            public float scaleY;
            public float colorVar;
            public float tiltX;
            public float tiltZ;
        }

        [Serializable]
        public sealed class LayerConfig
        {
            public Mesh mesh;
            public Material material;
        }

        private const int InstanceStride = 36;
        private const float ScatterRadius = 52f;
        private const float CellSize = 2.4f;
        private const float RebuildMoveThreshold = 3.5f;

        [SerializeField] private LayerConfig pebbles = new();
        [SerializeField] private LayerConfig groundLeaves = new();
        [SerializeField] private LayerConfig groundTwigs = new();
        [SerializeField] private LayerConfig pineNeedles = new();

        private TitanV004Field field;
        private EnvironmentWorldHost environment;
        private Transform focus;
        private GraphicsQualityPreset quality = GraphicsQualityPreset.Medium;

        private GraphicsBuffer pebbleBuf, leafBuf, twigBuf, needleBuf;
        private MaterialPropertyBlock pebbleMpb, leafMpb, twigMpb, needleMpb;
        private ProxyInstance[] pebbleStage, leafStage, twigStage, needleStage;
        private readonly List<ProxyInstance> pebbleList = new();
        private readonly List<ProxyInstance> leafList = new();
        private readonly List<ProxyInstance> twigList = new();
        private readonly List<ProxyInstance> needleList = new();
        private readonly Collider[] obstacleHits = new Collider[8];

        private int pebbleCount, leafCount, twigCount, needleCount;
        private Vector3 lastRebuildFocus = new(float.NaN, 0f, float.NaN);
        private int lastReadyCells = -1;
        private bool bound;

        public void ConfigureLayers(
            Mesh pebbleMesh, Material pebbleMat,
            Mesh leafMesh, Material leafMat,
            Mesh twigMesh, Material twigMat,
            Mesh needleMesh, Material needleMat)
        {
            pebbles.mesh = pebbleMesh; pebbles.material = pebbleMat;
            groundLeaves.mesh = leafMesh; groundLeaves.material = leafMat;
            groundTwigs.mesh = twigMesh; groundTwigs.material = twigMat;
            pineNeedles.mesh = needleMesh; pineNeedles.material = needleMat;
        }

        public void Bind(TitanV004Field worldField, EnvironmentWorldHost envHost, Transform target, GraphicsQualityPreset preset)
        {
            Close();
            if (!worldField || !envHost || !target) return;
            field = worldField;
            environment = envHost;
            focus = target;
            quality = preset;

            int cap = preset switch
            {
                GraphicsQualityPreset.Low => 1200,
                GraphicsQualityPreset.High => 3200,
                _ => 2000
            };

            InitLayer(pebbles, cap, ref pebbleBuf, ref pebbleMpb, ref pebbleStage);
            InitLayer(groundLeaves, cap, ref leafBuf, ref leafMpb, ref leafStage);
            InitLayer(groundTwigs, cap / 2, ref twigBuf, ref twigMpb, ref twigStage);
            InitLayer(pineNeedles, cap, ref needleBuf, ref needleMpb, ref needleStage);

            lastRebuildFocus = new Vector3(float.NaN, 0f, float.NaN);
            lastReadyCells = -1;
            bound = true;
            RebuildIfNeeded(force: true);
        }

        private static void InitLayer(LayerConfig cfg, int cap, ref GraphicsBuffer buf, ref MaterialPropertyBlock mpb, ref ProxyInstance[] stage)
        {
            if (cfg == null || !cfg.mesh || !cfg.material) return;
            buf = new GraphicsBuffer(GraphicsBuffer.Target.Structured, cap, InstanceStride);
            mpb = new MaterialPropertyBlock();
            mpb.SetBuffer("_Instances", buf);
            stage = new ProxyInstance[cap];
        }

        private void LateUpdate()
        {
            if (!bound || !focus) return;
            RebuildIfNeeded(force: false);
            var bounds = new Bounds(focus.position, new Vector3(ScatterRadius * 2f + 8f, 120f, ScatterRadius * 2f + 8f));
            DrawLayer(pebbles, pebbleCount, pebbleMpb, bounds);
            DrawLayer(groundLeaves, leafCount, leafMpb, bounds);
            DrawLayer(groundTwigs, twigCount, twigMpb, bounds);
            DrawLayer(pineNeedles, needleCount, needleMpb, bounds);
        }

        private void DrawLayer(LayerConfig cfg, int count, MaterialPropertyBlock mpb, Bounds bounds)
        {
            if (count <= 0 || cfg == null || !cfg.mesh || !cfg.material || mpb == null) return;
            var rp = new RenderParams(cfg.material)
            {
                worldBounds = bounds,
                matProps = mpb,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = true,
                layer = gameObject.layer
            };
            Graphics.RenderMeshPrimitives(rp, cfg.mesh, 0, count);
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

            pebbleList.Clear();
            leafList.Clear();
            twigList.Clear();
            needleList.Clear();

            var pebbleMask = new InfinigenMaskParams(scale: 0.15f, selectThresh: 0.50f, normalThresh: 0.70f, seedOffset: 307, taperDensity: true);
            var leafMask = new InfinigenMaskParams(scale: 0.10f, selectThresh: 0.52f, normalThresh: 0.70f, seedOffset: 409, taperDensity: true);
            var twigMask = new InfinigenMaskParams(scale: 0.15f, selectThresh: 0.55f, normalThresh: 0.70f, seedOffset: 521, taperDensity: true);
            var needleMask = new InfinigenMaskParams(scale: 0.12f, selectThresh: 0.48f, normalThresh: 0.60f, seedOffset: 631, taperDensity: true);

            int minGx = Mathf.FloorToInt((center.x - ScatterRadius) / CellSize);
            int maxGx = Mathf.CeilToInt((center.x + ScatterRadius) / CellSize);
            int minGz = Mathf.FloorToInt((center.z - ScatterRadius) / CellSize);
            int maxGz = Mathf.CeilToInt((center.z + ScatterRadius) / CellSize);
            float rSq = ScatterRadius * ScatterRadius;
            float qualityScale = quality == GraphicsQualityPreset.Low ? 0.6f : (quality == GraphicsQualityPreset.High ? 1.35f : 1.0f);

            for (int gz = minGz; gz <= maxGz; gz++)
            {
                for (int gx = minGx; gx <= maxGx; gx++)
                {
                    float cellCx = (gx + 0.5f) * CellSize;
                    float cellCz = (gz + 0.5f) * CellSize;
                    float ddx = cellCx - center.x;
                    float ddz = cellCz - center.z;
                    if (ddx * ddx + ddz * ddz > rSq) continue;

                    Vector3 probe = new Vector3(cellCx, center.y, cellCz);
                    if (!field.TrySurface(probe, out var cellHit)) continue;
                    if (!cellHit.collider || !cellHit.collider.TryGetComponent<TerrainCollider>(out _)) continue;
                    if (field.InWetChannel(cellHit.point)) continue;
                    if (!environment.TrySampleBiomeGrassWeights(cellHit.point, out float grassW, out float snowW)) continue;

                    bool onRoad = field.IsOverRoadOrTrail(cellHit.point);
                    Vector3 n = cellHit.normal;
                    float tiltX = Mathf.Clamp(-n.x / Mathf.Max(0.35f, n.y), -0.65f, 0.65f);
                    float tiltZ = Mathf.Clamp(-n.z / Mathf.Max(0.35f, n.y), -0.65f, 0.65f);
                    float invNy = 1f / Mathf.Max(n.y, 0.45f);

                    // 1. Pebbles (nonliving_domain: allowed near road shoulders & rocky/snow terrain)
                    if (pebbleStage != null && pebbleList.Count < pebbleStage.Length &&
                        InfinigenPlacementMask.Evaluate(cellHit.point, n.y, pebbleMask, out float pebTaper))
                    {
                        int nPeb = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(1f, 4f, pebTaper) * qualityScale));
                        EmitLayer(pebbleList, pebbleStage.Length, gx, gz, 11, nPeb, cellCx, cellCz, cellHit, invNy, tiltX, tiltZ,
                            minXZ: 0.7f, maxXZ: 1.55f, minY: 0.6f, maxY: 1.3f);
                    }

                    if (onRoad || snowW > 0.12f) continue;

                    // 2. Ground leaves (land_domain: temperate meadow/forest floors)
                    if (leafStage != null && leafList.Count < leafStage.Length && grassW >= 0.30f &&
                        InfinigenPlacementMask.Evaluate(cellHit.point, n.y, leafMask, out float leafTaper))
                    {
                        int nLeaf = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(1f, 5f, leafTaper) * qualityScale));
                        EmitLayer(leafList, leafStage.Length, gx, gz, 29, nLeaf, cellCx, cellCz, cellHit, invNy, tiltX, tiltZ,
                            minXZ: 0.75f, maxXZ: 1.45f, minY: 0.8f, maxY: 1.2f);
                    }

                    // 3. Ground twigs (land_domain: sparse scattered twigs)
                    if (twigStage != null && twigList.Count < twigStage.Length && grassW >= 0.24f &&
                        InfinigenPlacementMask.Evaluate(cellHit.point, n.y, twigMask, out float twigTaper))
                    {
                        int nTwig = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(1f, 2f, twigTaper) * qualityScale));
                        EmitLayer(twigList, twigStage.Length, gx, gz, 47, nTwig, cellCx, cellCz, cellHit, invNy, tiltX, tiltZ,
                            minXZ: 0.85f, maxXZ: 1.55f, minY: 0.9f, maxY: 1.25f);
                    }

                    // 4. Pine needles (pine_needle.py: forest/tundra patches)
                    if (needleStage != null && needleList.Count < needleStage.Length && grassW >= 0.25f &&
                        InfinigenPlacementMask.Evaluate(cellHit.point, n.y, needleMask, out float needleTaper))
                    {
                        int nNeedle = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(1f, 4f, needleTaper) * qualityScale));
                        EmitLayer(needleList, needleStage.Length, gx, gz, 71, nNeedle, cellCx, cellCz, cellHit, invNy, tiltX, tiltZ,
                            minXZ: 0.8f, maxXZ: 1.5f, minY: 0.8f, maxY: 1.2f);
                    }
                }
            }

            Upload(pebbleList, pebbleStage, pebbleBuf, out pebbleCount);
            Upload(leafList, leafStage, leafBuf, out leafCount);
            Upload(twigList, twigStage, twigBuf, out twigCount);
            Upload(needleList, needleStage, needleBuf, out needleCount);
        }

        private void EmitLayer(
            List<ProxyInstance> target, int cap, int gx, int gz, int salt, int count,
            float cellCx, float cellCz, in RaycastHit cellHit, float invNy, float tiltX, float tiltZ,
            float minXZ, float maxXZ, float minY, float maxY)
        {
            for (int k = 0; k < count && target.Count < cap; k++)
            {
                uint h = PatchMeadowGrassRenderer.HashCell(gx * 73856093 ^ ((k + salt) * 1664525), gz * 19349663 ^ ((k + salt) * 1013904223));
                float jx = (PatchMeadowGrassRenderer.HashFloat(h ^ 0xA24BAED5u) - 0.5f) * CellSize;
                float jz = (PatchMeadowGrassRenderer.HashFloat(h ^ 0x61C88647u) - 0.5f) * CellSize;
                float dy = Mathf.Clamp(-(cellHit.normal.x * jx + cellHit.normal.z * jz) * invNy, -1.1f, 1.1f);
                var pos = new Vector3(cellCx + jx, cellHit.point.y + dy, cellCz + jz);
                if (InsideSolidObstacle(pos)) continue;

                target.Add(new ProxyInstance
                {
                    pos = pos,
                    yaw = PatchMeadowGrassRenderer.HashFloat(h ^ 0x517CC1B7u) * Mathf.PI * 2f,
                    scaleXZ = Mathf.Lerp(minXZ, maxXZ, PatchMeadowGrassRenderer.HashFloat(h ^ 0x165667B1u)),
                    scaleY = Mathf.Lerp(minY, maxY, PatchMeadowGrassRenderer.HashFloat(h ^ 0x27D4EB2Fu)),
                    colorVar = PatchMeadowGrassRenderer.HashFloat(h ^ 0xC2B2AE35u),
                    tiltX = tiltX * 0.85f,
                    tiltZ = tiltZ * 0.85f
                });
            }
        }

        private bool InsideSolidObstacle(Vector3 pos)
        {
            int hits = Physics.OverlapSphereNonAlloc(pos + Vector3.up * 0.35f, 0.55f, obstacleHits, 1 << 0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                var c = obstacleHits[i];
                if (c && !c.TryGetComponent<TerrainCollider>(out _)) return true;
            }
            return false;
        }

        private static void Upload(List<ProxyInstance> list, ProxyInstance[] stage, GraphicsBuffer buf, out int count)
        {
            if (stage == null || buf == null) { count = 0; return; }
            count = Mathf.Min(list.Count, stage.Length);
            if (count > 0)
            {
                list.CopyTo(0, stage, 0, count);
                buf.SetData(stage, 0, 0, count);
            }
        }

        public void Close()
        {
            bound = false;
            pebbleCount = leafCount = twigCount = needleCount = 0;
            pebbleBuf?.Dispose(); pebbleBuf = null;
            leafBuf?.Dispose(); leafBuf = null;
            twigBuf?.Dispose(); twigBuf = null;
            needleBuf?.Dispose(); needleBuf = null;
            pebbleStage = leafStage = twigStage = needleStage = null;
            pebbleList.Clear(); leafList.Clear(); twigList.Clear(); needleList.Clear();
            field = null;
            environment = null;
            focus = null;
        }

        private void OnDisable() => Close();
    }
}
