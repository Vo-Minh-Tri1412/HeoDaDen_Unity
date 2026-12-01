using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    /// <summary>Applies LODGroups, fits missing trunk colliders, binds ReactiveMatter, and strips card/empty-collider artifacts.</summary>
    public static class CorridorPrefabDecorator
    {
        private const string DecoratorNodeName = "Reactive trunk (generated)";

        public static void DecorateAll(
            VegetationPaletteProfile palette,
            string worldObjectsFolder,
            string[] landscapeFolders,
            Func<Vector3, (float grass, float snow)> sampleBiome = null)
        {
            if (!palette) throw new ArgumentNullException(nameof(palette));

            if (Directory.Exists(worldObjectsFolder))
            {
                foreach (string file in Directory.GetFiles(worldObjectsFolder, "*.prefab"))
                {
                    string assetPath = file.Replace('\\', '/');
                    DecorateWorldObjectPrefab(assetPath, palette);
                }
            }

            foreach (string folder in landscapeFolders)
            {
                if (!Directory.Exists(folder)) continue;
                foreach (string file in Directory.GetFiles(folder, "*.prefab"))
                {
                    string assetPath = file.Replace('\\', '/');
                    DecorateLandscapePrefab(assetPath, palette, sampleBiome);
                }
            }
        }

        private static void DecorateWorldObjectPrefab(string assetPath, VegetationPaletteProfile palette)
        {
            var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (!prefabAsset || !palette.TryFind(prefabAsset, out var entry)) return;

            var root = PrefabUtility.LoadPrefabContents(assetPath);
            try
            {
                var renderers = root.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length > 0)
                {
                    foreach (var r in renderers)
                    {
                        if (r is ParticleSystemRenderer) continue;
                        r.shadowCastingMode = entry.shadowCasting;
                    }
                    EnsureLodGroup(root, entry.lodCullHeight, renderers.Where(r => r is not ParticleSystemRenderer).ToArray());
                }

                foreach (var light in root.GetComponentsInChildren<Light>(true))
                {
                    light.shadows = LightShadows.None;
                    light.renderMode = LightRenderMode.Auto;
                }

                if (entry.materialProfile)
                {
                    var col = root.GetComponentInChildren<Collider>(true);
                    var anchor = root.transform.Find("Combustion effect anchor");
                    if (!anchor) anchor = root.transform;
                    var visual = root.transform.Find("Presentation");
                    if (!visual) visual = root.transform;
                    if (col)
                    {
                        if (!root.TryGetComponent<ReactiveMatter>(out var matter))
                            matter = root.AddComponent<ReactiveMatter>();
                        matter.Configure(entry.materialProfile, col, visual, anchor, permanent: false);
                    }
                    // Migrate WorldObjects vegetation/props from eager EnvironmentBody + CombustibleBody to lazy ReactiveMatter.
                    var oldFuel = root.GetComponent<CombustibleBody>();
                    if (oldFuel) Object.DestroyImmediate(oldFuel);
                    var oldBody = root.GetComponent<EnvironmentBody>();
                    if (oldBody) Object.DestroyImmediate(oldBody);
                }

                PrefabUtility.SaveAsPrefabAsset(root, assetPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static bool ShouldDisableBakedMaterial(Material mat, GameObject go, HashSet<Material> disabledCards, VegetationPaletteProfile palette)
        {
            if (!mat) return false;
            if (disabledCards.Contains(mat)) return true;
            if (mat == palette.corridorWoodMaterial &&
                !go.TryGetComponent<CapsuleCollider>(out _) &&
                go.name.IndexOf("Gate", StringComparison.OrdinalIgnoreCase) < 0 &&
                go.name.IndexOf("Bridge", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return true;
            }
            return false;
        }

        private static bool ShouldDisableBakedBiomeMaterial(
            Material mat,
            Vector3 worldPos,
            Func<Vector3, (float grass, float snow)> sampleBiome)
        {
            if (!mat || sampleBiome == null) return false;
            var (_, snow) = sampleBiome(worldPos);
            string matName = mat.name;
            if ((matName.IndexOf("Rime spruce", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 matName.IndexOf("Snow pine", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 matName.IndexOf("Forest to snow", StringComparison.OrdinalIgnoreCase) >= 0) &&
                snow < 0.30f)
            {
                return true;
            }
            if (matName.IndexOf("Alder canopy", StringComparison.OrdinalIgnoreCase) >= 0 && snow > 0.30f)
                return true;
            return false;
        }

        private static bool AllowedInLandscapeBiome(GameObject source, Vector3 worldPos, Func<Vector3, (float grass, float snow)> sampleBiome)
        {
            if (sampleBiome == null || !source) return true;
            var (_, snow) = sampleBiome(worldPos);
            string n = source.name;
            bool isSnowOnly = n.IndexOf("Snow pine", StringComparison.OrdinalIgnoreCase) >= 0 ||
                              n.IndexOf("Rime spruce", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isLushGreen = n.IndexOf("Broadleaf", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               n.IndexOf("Gnarled", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               n.IndexOf("Young roundleaf", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               n.IndexOf("Shade shrub", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               n.IndexOf("Flowering", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               n.IndexOf("wildflower", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               n.IndexOf("fern", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               n.IndexOf("Grass_", StringComparison.OrdinalIgnoreCase) >= 0;
            if (isSnowOnly && snow < 0.30f) return false;
            if (isLushGreen && snow > 0.30f) return false;
            return true;
        }

        private static void DecorateLandscapePrefab(
            string assetPath,
            VegetationPaletteProfile palette,
            Func<Vector3, (float grass, float snow)> sampleBiome)
        {
            var root = PrefabUtility.LoadPrefabContents(assetPath);
            try
            {
                // Clean previously generated trunk helper nodes before regenerating cleanly.
                for (int i = root.transform.childCount - 1; i >= 0; i--)
                {
                    var child = root.transform.GetChild(i);
                    if (child.name == DecoratorNodeName)
                        Object.DestroyImmediate(child.gameObject);
                }

                // 1. Disable empty/degenerate MeshColliders to prevent PhysX runtime warnings.
                foreach (var mc in root.GetComponentsInChildren<MeshCollider>(true))
                {
                    if (!mc.sharedMesh || mc.sharedMesh.vertexCount == 0 || mc.sharedMesh.triangles.Length == 0)
                    {
                        mc.enabled = false;
                        continue;
                    }
                    var b = mc.sharedMesh.bounds;
                    if (b.size.sqrMagnitude < 0.0001f) mc.enabled = false;
                }

                var disabledCards = new HashSet<Material>(palette.cardMaterialsToDisable.Where(m => m));

                // 2. Strip legacy placeholder canopies/cards/wood chunks & apply gold-sample ReactiveMatter + distant LOD.
                foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mat = mr.sharedMaterial;
                    Vector3 samplePos = mr.bounds.size.sqrMagnitude > 0.001f
                        ? mr.bounds.center
                        : (mr.TryGetComponent<MeshFilter>(out var mrMf) && mrMf.sharedMesh
                            ? mr.transform.TransformPoint(mrMf.sharedMesh.bounds.center)
                            : mr.transform.position);
                    if (ShouldDisableBakedMaterial(mat, mr.gameObject, disabledCards, palette) ||
                        ShouldDisableBakedBiomeMaterial(mat, samplePos, sampleBiome))
                    {
                        mr.enabled = false;
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                        if (mr.TryGetComponent<Collider>(out var col)) col.enabled = false;
                        continue;
                    }

                    // Tag existing pre-authored capsule colliders (such as Alder trunk support) as lazy ReactiveMatter.
                    if (mr.gameObject.TryGetComponent<CapsuleCollider>(out var existingCap) &&
                        !existingCap.isTrigger && palette.woodProfile)
                    {
                        var oldFuel = mr.gameObject.GetComponent<CombustibleBody>();
                        if (oldFuel) Object.DestroyImmediate(oldFuel);
                        var oldBody = mr.gameObject.GetComponent<EnvironmentBody>();
                        if (oldBody) Object.DestroyImmediate(oldBody);
                        var visual = mr.transform.parent ? mr.transform.parent : mr.transform;
                        if (!mr.gameObject.TryGetComponent<ReactiveMatter>(out var matter))
                            matter = mr.gameObject.AddComponent<ReactiveMatter>();
                        matter.Configure(palette.woodProfile, existingCap, visual, mr.transform);
                        EnsureRendererShadowAndLod(mr, 0.003f, ShadowCastingMode.On);
                        continue;
                    }

                    if (mat && mr.enabled && mr.TryGetComponent<MeshFilter>(out var colliderMf) && colliderMf.sharedMesh &&
                        colliderMf.sharedMesh.vertexCount > 0 && colliderMf.sharedMesh.triangles.Length > 0 &&
                        colliderMf.sharedMesh.bounds.size.sqrMagnitude >= 0.0001f)
                    {
                        if (mat == palette.corridorRockMaterial)
                        {
                            mr.gameObject.layer = 0;
                            if (!mr.gameObject.TryGetComponent<MeshCollider>(out var mc))
                                mc = mr.gameObject.AddComponent<MeshCollider>();
                            mc.sharedMesh = colliderMf.sharedMesh;
                            mc.convex = false;
                            mc.isTrigger = false;
                            mc.enabled = true;
                        }
                        else if (mat.name.IndexOf("Trail", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 mat.name.IndexOf("Shoulder wash", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            if (mr.gameObject.TryGetComponent<MeshCollider>(out var trailMc))
                                Object.DestroyImmediate(trailMc);
                        }
                    }
                }

                // 3. Process Timberline / Corridor direct children.
                for (int i = 0; i < root.transform.childCount; i++)
                {
                    Transform child = root.transform.GetChild(i);
                    if (child.name == DecoratorNodeName) continue;

                    GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject);
                    if (source && palette.TryFind(source, out var entry))
                    {
                        if (!entry.disableInstance && !AllowedInLandscapeBiome(source, child.position, sampleBiome))
                        {
                            child.gameObject.SetActive(false);
                            continue;
                        }
                        if (!entry.disableInstance)
                            child.gameObject.SetActive(true);
                        ApplyPaletteEntryToChild(child, entry);
                        continue;
                    }

                    // Baked Corridor mesh chunks: disable ugly placeholder canopies/wood/ground cover; keep roads/rocks/bridges.
                    if (child.TryGetComponent<MeshRenderer>(out var chunkMr) && chunkMr.sharedMaterial)
                    {
                        var mat = chunkMr.sharedMaterial;
                        if (ShouldDisableBakedMaterial(mat, child.gameObject, disabledCards, palette) ||
                            (sampleBiome != null && mat.name.IndexOf("Forest to snow", StringComparison.OrdinalIgnoreCase) >= 0 && sampleBiome(child.position).snow < 0.25f))
                        {
                            chunkMr.enabled = false;
                            chunkMr.shadowCastingMode = ShadowCastingMode.Off;
                            if (child.TryGetComponent<Collider>(out var col)) col.enabled = false;
                            continue;
                        }

                        var mf = child.GetComponent<MeshFilter>();
                        var mesh = mf ? mf.sharedMesh : null;
                        if (mesh)
                        {
                            Vector3 scaled = Vector3.Scale(mesh.bounds.size, child.lossyScale);
                            bool tallHero = scaled.y >= 2.4f && Mathf.Max(scaled.x, scaled.z) < 28f;
                            chunkMr.shadowCastingMode = tallHero ? ShadowCastingMode.On : ShadowCastingMode.Off;
                            if (scaled.y < 14f && Mathf.Max(scaled.x, scaled.z) < 16f)
                                EnsureLodGroup(child.gameObject, 0.003f, new Renderer[] { chunkMr });
                        }
                    }

                    // Gold sample subtrees inside Corridor 4_4 ("Alder Run", "Rime Pass") keep their existing capsule trunks;
                    // bind ReactiveMatter on every CapsuleCollider inside them & strip eager EnvironmentBody/CombustibleBody if any.
                    foreach (var cap in child.GetComponentsInChildren<CapsuleCollider>(true))
                    {
                        if (cap.isTrigger) continue;
                        var go = cap.gameObject;
                        var oldFuel = go.GetComponent<CombustibleBody>();
                        if (oldFuel) Object.DestroyImmediate(oldFuel);
                        var oldBody = go.GetComponent<EnvironmentBody>();
                        if (oldBody) Object.DestroyImmediate(oldBody);
                        if (!go.TryGetComponent<ReactiveMatter>(out _) && palette.woodProfile)
                        {
                            var visual = go.GetComponent<Renderer>() != null ? go.transform : (go.transform.parent ? go.transform.parent : go.transform);
                            var matter = go.AddComponent<ReactiveMatter>();
                            matter.Configure(palette.woodProfile, cap, visual, go.transform);
                        }
                    }
                }

                foreach (var lg in root.GetComponentsInChildren<LODGroup>(true))
                {
                    var lods = lg.GetLODs();
                    if (lods != null && lods.Length > 0 && lods[lods.Length - 1].screenRelativeTransitionHeight > 0.006f)
                        ClampLodGroupCull(lg, 0.003f);
                }

                PrefabUtility.SaveAsPrefabAsset(root, assetPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void ApplyPaletteEntryToChild(Transform child, VegetationPaletteEntry entry)
        {
            if (entry.disableInstance)
            {
                child.gameObject.SetActive(false);
                return;
            }

            var renderers = child.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                if (r is ParticleSystemRenderer) continue;
                r.shadowCastingMode = entry.shadowCasting;
            }
            if (renderers.Length > 0) EnsureLodGroup(child.gameObject, entry.lodCullHeight, renderers);

            if (!entry.materialProfile) return;

            Collider targetCollider = child.GetComponentsInChildren<Collider>(true).FirstOrDefault(c => !c.isTrigger);
            if (!targetCollider && entry.addSolidBoxCollider && renderers.Length > 0)
            {
                Bounds localBounds = ComputeLocalRendererBounds(child, renderers);
                child.gameObject.layer = 0;
                var box = child.gameObject.AddComponent<BoxCollider>();
                box.isTrigger = false;
                box.size = new Vector3(
                    Mathf.Max(0.45f, localBounds.size.x * 0.84f),
                    Mathf.Max(0.35f, localBounds.size.y * 0.86f),
                    Mathf.Max(0.45f, localBounds.size.z * 0.84f));
                box.center = localBounds.center;
                child.localPosition -= Vector3.up * 0.14f;
                targetCollider = box;
            }
            else if (!targetCollider && entry.addTrunkCollider && renderers.Length > 0)
            {
                Bounds worldBounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) worldBounds.Encapsulate(renderers[i].bounds);
                var lossy = child.lossyScale;
                float sy = Mathf.Max(0.1f, Mathf.Abs(lossy.y));
                float sxz = Mathf.Max(0.1f, Mathf.Min(Mathf.Abs(lossy.x), Mathf.Abs(lossy.z)));
                float worldHeight = Mathf.Clamp(worldBounds.size.y * 0.72f, 1.4f, 6.5f);
                float worldRadius = Mathf.Clamp(Mathf.Min(worldBounds.size.x, worldBounds.size.z) * 0.14f, 0.22f, 0.75f);
                var cap = child.gameObject.AddComponent<CapsuleCollider>();
                cap.direction = 1;
                cap.height = worldHeight / sy;
                cap.radius = worldRadius / sxz;
                cap.center = new Vector3(0f, cap.height * 0.5f, 0f);
                targetCollider = cap;
            }

            if (targetCollider)
            {
                var anchor = child.Find("Combustion effect anchor");
                if (!anchor)
                {
                    var node = new GameObject("Combustion effect anchor");
                    node.transform.SetParent(child, false);
                    node.transform.localPosition = targetCollider is CapsuleCollider c ? new Vector3(0f, c.height * 0.22f, 0f) : Vector3.up * 0.35f;
                    anchor = node.transform;
                }
                if (!child.TryGetComponent<ReactiveMatter>(out var matter))
                    matter = child.gameObject.AddComponent<ReactiveMatter>();
                matter.Configure(entry.materialProfile, targetCollider, child, anchor);
            }
        }

        private static Bounds ComputeLocalRendererBounds(Transform root, Renderer[] renderers)
        {
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            bool any = false;
            var corners = new Vector3[8];
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (!r) continue;
                Bounds b = r.bounds;
                Vector3 min = b.min, max = b.max;
                corners[0] = new Vector3(min.x, min.y, min.z);
                corners[1] = new Vector3(max.x, min.y, min.z);
                corners[2] = new Vector3(min.x, max.y, min.z);
                corners[3] = new Vector3(max.x, max.y, min.z);
                corners[4] = new Vector3(min.x, min.y, max.z);
                corners[5] = new Vector3(max.x, min.y, max.z);
                corners[6] = new Vector3(min.x, max.y, max.z);
                corners[7] = new Vector3(max.x, max.y, max.z);
                for (int c = 0; c < 8; c++)
                {
                    Vector3 lp = root.InverseTransformPoint(corners[c]);
                    if (!any) { bounds = new Bounds(lp, Vector3.zero); any = true; }
                    else bounds.Encapsulate(lp);
                }
            }
            return any ? bounds : new Bounds(Vector3.up * 0.5f, Vector3.one);
        }

        private static void AddCorridorTrunkReactiveNodes(Transform prefabRoot, Transform chunk, Mesh mesh,
            ReactiveMaterialProfile woodProfile)
        {
            // Split disconnected vertices in a batched Corridor wood chunk into individual trunk bounds so every tree is clickable/burnable.
            var verts = mesh.vertices;
            var tris = mesh.triangles;
            if (verts == null || verts.Length == 0 || tris == null || tris.Length == 0) return;

            var parent = new int[verts.Length];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;

            int Find(int x)
            {
                while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; }
                return x;
            }
            void Union(int a, int b)
            {
                int ra = Find(a), rb = Find(b);
                if (ra != rb) parent[rb] = ra;
            }

            for (int t = 0; t + 2 < tris.Length; t += 3)
            {
                Union(tris[t], tris[t + 1]);
                Union(tris[t + 1], tris[t + 2]);
            }

            var islands = new Dictionary<int, Bounds>();
            for (int i = 0; i < verts.Length; i++)
            {
                int r = Find(i);
                Vector3 wp = chunk.TransformPoint(verts[i]);
                if (!islands.TryGetValue(r, out var b)) islands[r] = new Bounds(wp, Vector3.zero);
                else { b.Encapsulate(wp); islands[r] = b; }
            }

            foreach (var b in islands.Values)
            {
                if (b.size.y < 1.1f || Mathf.Max(b.size.x, b.size.z) > 10f) continue;
                var node = new GameObject(DecoratorNodeName);
                node.transform.SetParent(prefabRoot, false);
                node.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);
                float h = Mathf.Clamp(b.size.y * 0.85f, 1.4f, 6.0f);
                float rad = Mathf.Clamp(Mathf.Min(b.size.x, b.size.z) * 0.34f, 0.22f, 0.85f);
                var cap = node.AddComponent<CapsuleCollider>();
                cap.direction = 1;
                cap.height = h;
                cap.radius = rad;
                cap.center = Vector3.up * (h * 0.5f);
                var anchor = new GameObject("Combustion effect anchor").transform;
                anchor.SetParent(node.transform, false);
                anchor.localPosition = Vector3.up * Mathf.Min(1.25f, h * 0.4f);
                var matter = node.AddComponent<ReactiveMatter>();
                matter.Configure(woodProfile, cap, chunk, anchor);
            }
        }

        private static void EnsureRendererShadowAndLod(MeshRenderer mr, float cullHeight, ShadowCastingMode shadows)
        {
            mr.shadowCastingMode = shadows;
            var parentLod = mr.GetComponentInParent<LODGroup>(true);
            if (parentLod && parentLod.gameObject != mr.gameObject)
            {
                parentLod.fadeMode = LODFadeMode.None;
                parentLod.animateCrossFading = false;
                return;
            }
            EnsureLodGroup(mr.gameObject, cullHeight, new Renderer[] { mr });
        }

        private static void EnsureLodGroup(GameObject target, float cullHeight, Renderer[] renderers)
        {
            var childLods = target.GetComponentsInChildren<LODGroup>(true).Where(g => g.gameObject != target).ToArray();
            if (childLods.Length > 0)
            {
                if (target.TryGetComponent<LODGroup>(out var redundantOuter))
                    Object.DestroyImmediate(redundantOuter);
                float targetCull = Mathf.Clamp(cullHeight, 0.001f, 0.08f);
                foreach (var childLod in childLods)
                    ClampLodGroupCull(childLod, targetCull);
                return;
            }

            if (!target.TryGetComponent<LODGroup>(out var lod)) lod = target.AddComponent<LODGroup>();
            lod.fadeMode = LODFadeMode.None;
            lod.animateCrossFading = false;
            lod.SetLODs(new[] { new LOD(Mathf.Clamp(cullHeight, 0.001f, 0.08f), renderers) });
            lod.RecalculateBounds();
        }

        private static void ClampLodGroupCull(LODGroup lod, float targetCull)
        {
            lod.fadeMode = LODFadeMode.None;
            lod.animateCrossFading = false;
            var lods = lod.GetLODs();
            if (lods != null && lods.Length > 0)
            {
                int last = lods.Length - 1;
                lods[last].screenRelativeTransitionHeight = targetCull;
                for (int i = last - 1; i >= 0; i--)
                {
                    if (lods[i].screenRelativeTransitionHeight <= lods[i + 1].screenRelativeTransitionHeight + 0.01f)
                        lods[i].screenRelativeTransitionHeight = Mathf.Min(0.95f, lods[i + 1].screenRelativeTransitionHeight + 0.05f);
                }
                lod.SetLODs(lods);
            }
            lod.RecalculateBounds();
        }
    }
}
