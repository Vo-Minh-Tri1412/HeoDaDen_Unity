using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.World.Runtime.Ecosystem;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MochiGrove.World.Editor.Ecosystem
{
    /// <summary>
    /// Turns imported models into placeable variants. Poly Haven glTF files pack several variants side by side in one
    /// file; each top-level child becomes its own prefab with its pivot at the bottom centre. Variants are cached as
    /// prefabs so scenes reference small prefab instances instead of whole duplicated hierarchies.
    /// </summary>
    public sealed class EcosystemVariantLibrary
    {
        public const string Root = "Assets/MochiGrove/World/Generated/Ecosystem/Variants/ENV2";
        public const string MaterialsRoot = "Assets/MochiGrove/World/Generated/Ecosystem/Materials/ENV2";

        public readonly struct Variant
        {
            public readonly GameObject Prefab;
            public readonly float Height;
            public Variant(GameObject prefab, float height) { Prefab = prefab; Height = height; }
        }

        private readonly Dictionary<(GameObject, bool, string, float, bool, string, bool, bool, string), Variant[]> cache = new();
        private readonly Dictionary<(Material, float, bool, bool), Material> materials = new();
        private readonly EcosystemReactiveBake reactive = new();

        private static readonly string[] HelperNodes = { "Back", "Ref_plane", "Ground", "Man ref", "Plane", "Plane.004", "Sun" };

        /// <param name="snow">0..1 snow cover baked into the variant's materials (a separate cached set when above 0).</param>
        public Variant[] Get(EcosystemSpecies species, float snow, EcosystemLayer layer)
        {
            bool crownNormals = layer.crownRadius > 0f;
            bool detail = layer.renderMode == EcosystemRenderMode.TerrainDetail;
            bool solid = !detail && layer.footprintRadius > 0f;
            EcosystemReactiveBake.ValidateSlots(species);
            string slotSignature = EcosystemReactiveBake.SlotSignature(species);
            bool snowy = snow > 0.001f;
            var key = (species.model, species.splitVariants, (species.variantGroup ?? "") + "|" + (species.variantFilter ?? ""),
                snow, crownNormals, species.foliageMaterials ?? "", detail, solid, slotSignature);
            if (cache.TryGetValue(key, out var variants)) return variants;
            string modelPath = AssetDatabase.GetAssetPath(species.model);
            if (string.IsNullOrEmpty(modelPath)) throw new InvalidDataException("Species model is not an asset: " + species.model.name);
            string folder = Root + "/" + Sanitize(Path.GetFileNameWithoutExtension(modelPath)) + "_" + Hash(modelPath) +
                            (string.IsNullOrWhiteSpace(species.variantGroup) ? "" : "_" + Sanitize(species.variantGroup)) + (snowy ? "_snow_" + BitConverter.SingleToInt32Bits(snow).ToString("x8") : "")
                            + (crownNormals ? "_crown" : "")
                            + (string.IsNullOrWhiteSpace(species.foliageMaterials) ? "" : "_" + Hash(species.foliageMaterials))
                            + (detail ? "_detail" : solid ? "_solid" : "")
                            + (slotSignature.Length == 0 ? "" : "_" + Hash(slotSignature));
            WorldAssetFiles.EnsureFolder(folder);

            var sources = new List<Transform>();
            if (species.splitVariants)
            {
                // Packs nest their variants under single-child wrappers (Sketchfab_model / file.fbx / RootNode).
                var parent = species.model.transform;
                while (parent.childCount == 1 && parent.GetChild(0).childCount > 0) parent = parent.GetChild(0);
                if (!string.IsNullOrWhiteSpace(species.variantGroup))
                    parent = parent.Find(species.variantGroup)
                             ?? throw new InvalidDataException($"{species.model.name} has no variant group '{species.variantGroup}'.");
                var filters = (species.variantFilter ?? "").Split(',').Select(f => f.Trim()).Where(f => f.Length > 0).ToArray();
                foreach (Transform child in parent)
                    if (IsLod0OrPlain(child.name) && !HelperNodes.Contains(child.name) &&
                        child.GetComponentInChildren<Renderer>(true) &&
                        (filters.Length == 0 || filters.Any(f => child.name.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0)))
                        sources.Add(child);
                if (sources.Count == 0 && filters.Length > 0)
                    throw new InvalidDataException($"No variant of {species.model.name} matches '{species.variantFilter}'.");
            }
            // A single-variant file is imported with that variant as the model root: keep the whole model.
            bool split = sources.Count > 1 || (sources.Count == 1 &&
                (!string.IsNullOrWhiteSpace(species.variantFilter) || !string.IsNullOrWhiteSpace(species.variantGroup)));
            if (!split)
            {
                sources.Clear();
                sources.Add(species.model.transform);
            }

            var leafSlots = (species.foliageMaterials ?? "").Split(',').Select(name => name.Trim()).Where(name => name.Length > 0).ToArray();
            variants = sources.Select(source => Build(source, folder, split, snow, crownNormals, leafSlots, species, detail, solid)).ToArray();
            cache.Add(key, variants);
            return variants;
        }

        /// <summary>
        /// Terrain details need the mesh on the prototype root. Returns a single-mesh prefab next to the variant, or null
        /// when the variant is built from several meshes (such variants stay as placed instances).
        /// </summary>
        public GameObject DetailPrefab(Variant variant)
        {
            // "_detail2": meshes are baked in the variant's space (v1 copied the raw mesh and lost source unit scale,
            // e.g. Megascans centimetre meshes rendered 100x too large).
            string path = AssetDatabase.GetAssetPath(variant.Prefab).Replace(".prefab", "_detail2.prefab");
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing) return existing;
            var filters = variant.Prefab.GetComponentsInChildren<MeshFilter>(true);
            var lodGroup = variant.Prefab.GetComponent<LODGroup>();
            if (lodGroup)
            {
                // Ground cover is dense: use the LOD2 mesh (about 1k triangles for scanned grass) or the last available.
                var lods = lodGroup.GetLODs();
                var level = lods[Mathf.Min(2, lods.Length - 1)].renderers.Where(r => r).ToArray();
                filters = level.Select(r => r.GetComponent<MeshFilter>()).Where(f => f).ToArray();
            }
            if (filters.Length != 1 || !filters[0].sharedMesh) return null;
            var source = filters[0].GetComponent<MeshRenderer>();
            if (!source) return null;
            // Ground-cover cards are lit like the ground: normals point up, so back faces of thin blades do not go black.
            string meshPath = path.Replace("_detail2.prefab", "_detail2_mesh.asset");
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (!mesh)
            {
                mesh = Object.Instantiate(filters[0].sharedMesh);
                mesh.name = Path.GetFileNameWithoutExtension(meshPath);
                // Bake the node transform (unit scale, axis rotation, offset) relative to the variant root.
                var toRoot = variant.Prefab.transform.worldToLocalMatrix * filters[0].transform.localToWorldMatrix;
                var vertices = mesh.vertices;
                for (int v = 0; v < vertices.Length; v++) vertices[v] = toRoot.MultiplyPoint3x4(vertices[v]);
                mesh.vertices = vertices;
                mesh.RecalculateBounds();
                mesh.normals = Enumerable.Repeat(Vector3.up, mesh.vertexCount).ToArray();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            try
            {
                root.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = root.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = source.sharedMaterials;
                var variantMap = variant.Prefab.GetComponent<ReactiveMaterialMap>();
                if (variantMap)
                {
                    var slots = new ReactiveMaterialProfile[renderer.sharedMaterials.Length];
                    for (int i = 0; i < slots.Length; i++) slots[i] = variantMap.ProfileFor(source, i);
                    var primary = slots.FirstOrDefault(profile => profile);
                    root.AddComponent<ReactiveMaterialMap>().Configure(primary, new[] { new ReactiveRendererSlots(renderer, slots) });
                }
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
                if (!success) throw new IOException("Could not save detail prototype " + path);
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// Terrain tree prototypes need an LODGroup (or a mesh) on the prefab root. Wraps a variant in an LODGroup that
        /// culls small objects early (ground clutter) and large ones late (trees). Returns the cached prefab.
        /// </summary>
        public GameObject TreePrefab(Variant variant)
        {
            string path = AssetDatabase.GetAssetPath(variant.Prefab).Replace(".prefab", "_tree.prefab");
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing) return existing;
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            try
            {
                var body = (GameObject)PrefabUtility.InstantiatePrefab(variant.Prefab, root.transform);
                body.transform.localPosition = Vector3.zero;
                var renderers = root.GetComponentsInChildren<Renderer>(true);
                float cull = variant.Height < 0.6f ? 0.06f : variant.Height < 3f ? 0.025f : 0.006f;
                var inner = body.GetComponent<LODGroup>();
                if (inner) PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                LOD[] lods;
                if (inner)
                {
                    // Terrain trees take one LODGroup on the root: lift the variant's levels up and end at the cull height.
                    lods = inner.GetLODs().Where(l => l.screenRelativeTransitionHeight > cull).ToArray();
                    if (lods.Length == 0) lods = new[] { inner.GetLODs()[0] };
                    lods[lods.Length - 1].screenRelativeTransitionHeight = cull;
                    Object.DestroyImmediate(inner);
                }
                else lods = new[] { new LOD(cull, renderers) };
                var group = root.AddComponent<LODGroup>();
                group.SetLODs(lods);
                group.RecalculateBounds();
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
                if (!success) throw new IOException("Could not save tree prototype " + path);
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private Variant Build(Transform source, string folder, bool split, float snow, bool crownNormals, string[] leafSlots,
            EcosystemSpecies species, bool detail, bool solid)
        {
            string path = folder + "/" + Sanitize(split ? source.name : "whole") + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing) return new Variant(existing, MeasureHeight(existing));

            var wrapper = new GameObject(Path.GetFileNameWithoutExtension(path));
            try
            {
                var body = Object.Instantiate(source.gameObject, wrapper.transform);
                body.name = source.name;
                if (split)
                {
                    // Keep the orientation and scale the wrappers above this variant gave it (e.g. -90° and 0.01 from FBX).
                    body.transform.localPosition = Vector3.zero;
                    body.transform.localRotation = source.rotation;
                    body.transform.localScale = source.lossyScale;
                }
                else body.transform.localPosition = Vector3.zero;
                // Packs ship their own LOD1+/billboard children: the variant keeps LOD0 only.
                // Keep the lowest LOD present among siblings (some scans ship only LOD2).
                foreach (var child in body.GetComponentsInChildren<Transform>(true).Where(t => t != body.transform).ToArray())
                {
                    if (!child || child.parent == null) continue;
                    int lod = LodIndex(child.name);
                    bool billboard = child.name.IndexOf("Billboard", StringComparison.OrdinalIgnoreCase) >= 0;
                    int lowest = child.parent.Cast<Transform>().Select(t => LodIndex(t.name)).Where(i => i >= 0).DefaultIfEmpty(-1).Min();
                    if (billboard || (lod > 0 && lod > lowest)) Object.DestroyImmediate(child.gameObject);
                }
                RemoveGroundPlates(wrapper);
                var bounds = Bounds(wrapper);
                var levels = new List<GameObject> { body };
                if (split) levels.AddRange(LodSiblings(source).Select(sibling =>
                {
                    var level = Object.Instantiate(sibling.gameObject, wrapper.transform);
                    level.name = sibling.name;
                    level.transform.localPosition = sibling.position - source.position;
                    level.transform.localRotation = sibling.rotation;
                    level.transform.localScale = sibling.lossyScale;
                    return level;
                }));
                foreach (var level in levels)
                    level.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                if (levels.Count > 1)
                {
                    // Scanned plants ship LOD0 at 20-80k triangles; thousands of LOD0 instances exhaust memory.
                    var heights = new[] { 0.3f, 0.12f, 0.04f, 0.012f, 0.004f };
                    var lods = levels.Select((level, i) => new LOD(
                        i == levels.Count - 1 ? Mathf.Min(0.008f, heights[Mathf.Min(i, heights.Length - 1)]) : heights[Mathf.Min(i, heights.Length - 1)],
                        level.GetComponentsInChildren<Renderer>(true))).ToArray();
                    var group = wrapper.AddComponent<LODGroup>();
                    group.SetLODs(lods);
                    group.RecalculateBounds();
                }
                foreach (var collider in wrapper.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
                var renderers = wrapper.GetComponentsInChildren<Renderer>(true);
                var profiles = new ReactiveRendererSlots[renderers.Length];
                var foliage = Shader.Find("MochiGrove/Foliage") ?? throw new InvalidOperationException("No foliage shader found.");
                var crown = new Bounds();
                bool foundCrown = false;
                if (crownNormals)
                {
                    foreach (var renderer in body.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (!renderer.sharedMaterials.Any(m => ConvertMaterial(m, 0, leafSlots.Contains(m ? m.name : ""), false)?.shader == foliage)) continue;
                        if (foundCrown) crown.Encapsulate(renderer.bounds);
                        else crown = renderer.bounds;
                        foundCrown = true;
                    }
                }

                for (int i = 0; i < renderers.Length; i++)
                {
                    var renderer = renderers[i];
                    var imported = renderer.sharedMaterials;
                    var leaves = Array.ConvertAll(imported, m => leafSlots.Contains(m ? m.name : ""));
                    var converted = new Material[imported.Length];
                    for (int j = 0; j < imported.Length; j++)
                        converted[j] = ConvertMaterial(imported[j], snow, leaves[j], false);
                    if (foundCrown && converted.Any(m => m && m.shader == foliage) && renderer is MeshRenderer && renderer.TryGetComponent<MeshFilter>(out var filter) &&
                        filter.sharedMesh && filter.sharedMesh.isReadable)
                    {
                        bool[] leafSubmeshes = Array.ConvertAll(converted, m => m && m.shader == foliage);
                        string meshPath = folder + "/" + wrapper.name + "_crown_" + i + ".asset";
                        if (EcosystemCrownMesh.Bake(filter, crown.center, leafSubmeshes, meshPath))
                        {
                            for (int j = 0; j < imported.Length; j++)
                                if (leafSubmeshes[j]) converted[j] = ConvertMaterial(imported[j], snow, leaves[j], true);
                        }
                    }
                    renderer.sharedMaterials = converted;
                    var slots = new ReactiveMaterialProfile[imported.Length];
                    for (int j = 0; j < slots.Length; j++)
                        slots[j] = reactive.Resolve(species, imported[j], converted[j], j, crownNormals, detail);
                    profiles[i] = new ReactiveRendererSlots(renderer, slots);
                }
                reactive.LabelVariant(wrapper, profiles, solid, path);
                var prefab = PrefabUtility.SaveAsPrefabAsset(wrapper, path, out bool success);
                if (!success || !prefab) throw new IOException("Could not save ecosystem variant " + path);
                return new Variant(prefab, bounds.size.y);
            }
            finally
            {
                Object.DestroyImmediate(wrapper);
            }
        }

        private Material ConvertMaterial(Material source, float snow, bool forceLeaf, bool crownNormals)
        {
            if (!source) return source;
            var key = (source, snow, forceLeaf, crownNormals);
            if (materials.TryGetValue(key, out var material)) return material;
            var foliage = FoliageMaterial(source, forceLeaf, crownNormals);
            material = snow > 0.001f ? SnowMaterial(source, foliage, snow, crownNormals) :
                foliage != source ? foliage : ReactiveOpaqueGltf(source);
            materials.Add(key, material);
            return material;
        }

        private static Material ReactiveOpaqueGltf(Material source)
        {
            if (!source.shader || source.shader.name != "Shader Graphs/glTF-pbrMetallicRoughness" ||
                source.renderQueue >= (int)RenderQueue.AlphaTest ||
                source.IsKeywordEnabled("_ALPHATEST_ON") ||
                (source.HasFloat("_Surface") && source.GetFloat("_Surface") > 0.5f)) return source;
            WorldAssetFiles.EnsureFolder(MaterialsRoot);
            string path = MaterialsRoot + "/" + Sanitize(source.name) + "_" + Identity(source) + "_reactivePbr.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            var shader = Shader.Find("MochiGrove/ReactiveGltfOpaque")
                ?? throw new InvalidOperationException("Reactive glTF shader not found.");
            material = new Material(shader);
            // The fork keeps the glTF graph property names, channel bindings, tiling and keywords.
            material.CopyPropertiesFromMaterial(source);
            material.name = source.name;
            material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        // glTF cutout cards use alpha-to-coverage and blended cards skip the shadow/depth passes.
        // Use the same clipped material for both, including leaf slots identified by the species author.
        private static Material FoliageMaterial(Material source, bool forceLeaf, bool crownNormals)
        {
            bool coverage = (source.HasFloat("_AlphaToMask") && source.GetFloat("_AlphaToMask") > 0.5f)
                || (source.HasFloat("alphaCutoff") && source.IsKeywordEnabled("_ALPHATEST_ON"));
            bool blended = (source.HasFloat("_Surface") && source.GetFloat("_Surface") > 0.5f)
                || source.renderQueue >= (int)RenderQueue.Transparent;
            var albedo = Texture(source, "baseColorTexture", "diffuseTexture", "_BaseMap", "_MainTex");
            bool useAlpha = (forceLeaf || coverage || blended || LooksLikeFoliage(source.name + " " + (albedo ? albedo.name : "")))
                && HasTransparency(albedo);
            var cutout = useAlpha ? null : CutoutFromBlackBackground(albedo, forceLeaf || coverage || blended ? 0.3f : 0.6f);
            if (!forceLeaf && !coverage && !blended && !useAlpha && !cutout) return source;

            string folder = MaterialsRoot;
            WorldAssetFiles.EnsureFolder(folder);
            string path = folder + "/" + Sanitize(source.name) + "_" + Identity(source) + (forceLeaf ? "_leaf" : "") + (crownNormals ? "_crown.mat" : "_lit.mat");
            var lit = Shader.Find("MochiGrove/Foliage")
                      ?? throw new InvalidOperationException("No foliage shader found.");
            var copy = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = !copy;
            if (created) copy = new Material(lit);
            copy.shader = lit;
            copy.name = source.name;
            copy.enableInstancing = true;
            var normal = Texture(source, "normalTexture", "_BumpMap");
            copy.SetTexture("_BaseMap", cutout ? cutout : albedo);
            var tint = source.HasColor("baseColorFactor") ? source.GetColor("baseColorFactor") : Color.white;
            copy.SetColor("_BaseColor", new Color(tint.r, tint.g, tint.b, 1f));
            copy.SetTexture("_BumpMap", normal);
            float bump = source.HasFloat("normalTexture_scale") ? source.GetFloat("normalTexture_scale") : 1f;
            copy.SetFloat("_BumpScale", normal ? bump * (crownNormals ? 0.32f : 1f) : 0f);
            float cutoff = cutout ? 0.5f : !blended && source.HasFloat("alphaCutoff") ? source.GetFloat("alphaCutoff") : 0.28f;
            copy.SetFloat("_Cutoff", Mathf.Clamp(cutoff, 0.1f, 0.6f));
            copy.SetFloat("_CrownNormals", crownNormals ? 1f : 0f);
            copy.SetFloat("_Wrap", crownNormals ? 0.64f : 0.55f);
            copy.SetFloat("_Translucency", crownNormals ? 1.18f : 1f);
            copy.SetColor("_TranslucencyColor", new Color(1f, 0.95f, 0.78f));
            copy.SetFloat("_AmbientBoost", 1.35f);
            copy.SetOverrideTag("RenderType", "TransparentCutout");
            copy.renderQueue = (int)RenderQueue.AlphaTest;
            if (created) AssetDatabase.CreateAsset(copy, path);
            else EditorUtility.SetDirty(copy);
            return copy;
        }

        public const string TexturesRoot = "Assets/MochiGrove/World/Generated/Ecosystem/Textures";

        /// <summary>
        /// Some vendor foliage was downloaded with JPG base colour, which drops the alpha that cuts grass blades and
        /// flower cards out of their black background, so the cards render as dark slabs. When a texture has a black
        /// background, rebuild a cut-out PNG: alpha from brightness, colour dilated into the transparent area so
        /// mip-maps do not fringe dark. Returns null for textures that already carry their shape in the mesh.
        /// </summary>
        /// <summary>
        /// Showcase exports often bake a ground disc or grass plate under the model (a green square on the terrain).
        /// Removes renderers that are flat, wide and sit at the base, when the model has other renderers.
        /// </summary>
        private static void RemoveGroundPlates(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length < 2) return;
            var all = Bounds(root);
            float width = Mathf.Max(all.size.x, all.size.z);
            foreach (var renderer in renderers)
            {
                var b = renderer.bounds;
                bool flat = b.size.y < all.size.y * 0.03f;
                bool atBase = b.min.y < all.min.y + all.size.y * 0.05f;
                bool wide = Mathf.Max(b.size.x, b.size.z) > width * 0.25f;
                if (flat && atBase && wide) Object.DestroyImmediate(renderer.gameObject);
            }
        }

        private static bool LooksLikeFoliage(string name) =>
            System.Text.RegularExpressions.Regex.IsMatch(name, "leaf|leaves|foliage|needle|grass|frond|twig|card|plant|fern|flower|petal|bush|shrub",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        /// <summary>True when at least 5% of the texture is transparent (alpha below 0.5). Works for unreadable sub-assets.</summary>
        private static bool HasTransparency(Texture source)
        {
            if (!(source is Texture2D texture) ||
                !UnityEngine.Experimental.Rendering.GraphicsFormatUtility.HasAlphaChannel(texture.graphicsFormat)) return false;
            const int size = 64;
            var target = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var previous = RenderTexture.active;
            var probe = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            try
            {
                Graphics.Blit(texture, target);
                RenderTexture.active = target;
                probe.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                int transparent = probe.GetPixels32().Count(p => p.a < 128);
                return transparent > size * size * 0.05f;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(probe);
            }
        }

        private static Texture2D CutoutFromBlackBackground(Texture source, float minimumBlackShare)
        {
            string sourcePath = source ? AssetDatabase.GetAssetPath(source) : null;
            if (string.IsNullOrEmpty(sourcePath) || !sourcePath.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)) return null;
            string path = TexturesRoot + "/" + Path.GetFileNameWithoutExtension(sourcePath) + "_cutout.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing) return existing;

            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!image.LoadImage(File.ReadAllBytes(sourcePath))) return null;
                var pixels = image.GetPixels32();
                int black = 0;
                for (int i = 0; i < pixels.Length; i += 7)
                    if (Math.Max(pixels[i].r, Math.Max(pixels[i].g, pixels[i].b)) < 5) black++;
                if (black < pixels.Length / 7 * minimumBlackShare) return null;

                long r = 0, g = 0, b = 0, count = 0;
                var alpha = new byte[pixels.Length];
                for (int i = 0; i < pixels.Length; i++)
                {
                    int max = Math.Max(pixels[i].r, Math.Max(pixels[i].g, pixels[i].b));
                    alpha[i] = (byte)Mathf.RoundToInt(255f * EcosystemScatter.SmoothStep(4f, 16f, max));
                    if (alpha[i] > 200) { r += pixels[i].r; g += pixels[i].g; b += pixels[i].b; count++; }
                }
                var fill = count > 0 ? new Color32((byte)(r / count), (byte)(g / count), (byte)(b / count), 0) : new Color32(60, 80, 40, 0);
                for (int i = 0; i < pixels.Length; i++)
                {
                    float a = alpha[i] / 255f;
                    pixels[i] = Color32.Lerp(fill, new Color32(pixels[i].r, pixels[i].g, pixels[i].b, 255), a);
                    pixels[i].a = alpha[i];
                }
                image.SetPixels32(pixels);
                WorldAssetFiles.EnsureFolder(TexturesRoot);
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(image);
            }
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = 0.5f;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture Texture(Material source, params string[] names)
        {
            foreach (string name in names)
                if (source.HasTexture(name) && source.GetTexture(name))
                    return source.GetTexture(name);
            return null;
        }

        /// <summary>Asset path plus local file id: two sub-materials with the same name in one model stay distinct.</summary>
        private static string Identity(Material material)
        {
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(material, out string guid, out long local);
            return Hash(AssetDatabase.GetAssetPath(material) + "#" + local);
        }

        /// <summary>
        /// Snow-covered copy of a material: foliage keeps the foliage shader with snow on upward-facing needles and
        /// leaves; opaque bark, wood and rock move to the SnowLit shader with snow on their upper surfaces.
        /// </summary>
        private static Material SnowMaterial(Material source, Material foliage, float snow, bool crownNormals)
        {
            if (!source) return source;
            // Ice carries its own snow on top; never convert it to snow-lit rock.
            if (source.shader && source.shader.name == "MochiGrove/Ice") return source;
            string folder = MaterialsRoot;
            WorldAssetFiles.EnsureFolder(folder);
            bool isFoliage = foliage != source;
            string path = folder + "/" + Sanitize(source.name) + "_" + Identity(isFoliage ? foliage : source)
                + "_" + BitConverter.SingleToInt32Bits(snow).ToString("x8") + (isFoliage && crownNormals ? "_snowcrown.mat" : "_snow.mat");
            var copy = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = !copy;
            if (isFoliage)
            {
                if (created) copy = new Material(foliage);
                else copy.CopyPropertiesFromMaterial(foliage);
                copy.shader = foliage.shader;
            }
            else
            {
                var shader = Shader.Find("MochiGrove/SnowLit") ?? throw new InvalidOperationException("SnowLit shader not found.");
                if (created) copy = new Material(shader);
                copy.shader = shader;
                copy.SetTexture("_BaseMap", Texture(source, "baseColorTexture", "diffuseTexture", "_BaseMap", "_MainTex"));
                var tint = source.HasColor("baseColorFactor") ? source.GetColor("baseColorFactor")
                    : source.HasColor("diffuseFactor") ? source.GetColor("diffuseFactor") : Color.white;
                copy.SetColor("_BaseColor", new Color(tint.r, tint.g, tint.b, 1f));
                var normal = Texture(source, "normalTexture", "_BumpMap");
                copy.SetTexture("_BumpMap", normal);
                copy.SetFloat("_BumpScale", normal ? 1f : 0f);
            }
            copy.name = source.name + " (snow)";
            copy.enableInstancing = true;
            copy.SetFloat("_SnowAmount", snow);
            if (created) AssetDatabase.CreateAsset(copy, path);
            else EditorUtility.SetDirty(copy);
            return copy;
        }

        private static string Hash(string text)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char c in text) h = (h ^ c) * 16777619;
                return h.ToString("x8");
            }
        }

        private static float MeasureHeight(GameObject prefab)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try { return Bounds(instance).size.y; }
            finally { Object.DestroyImmediate(instance); }
        }

        private static Bounds Bounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new InvalidDataException("Variant has no renderer: " + root.name);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            if (bounds.size.y <= 0.001f) throw new InvalidDataException("Variant has a flat bounds: " + root.name);
            return bounds;
        }

        /// <summary>LOD1+ or billboard nodes (e.g. "Pine_big_1_LOD2", "..._Billboard_LOD3"); "_LOD0_Mat_0" or "_LOD0.fbx" are kept.</summary>
        private static bool IsSecondaryLod(string name) =>
            name.IndexOf("Billboard", StringComparison.OrdinalIgnoreCase) >= 0 ||
            System.Text.RegularExpressions.Regex.IsMatch(name, @"_LOD[1-9]", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        private static bool IsLod0OrPlain(string name) => !IsSecondaryLod(name);

        /// <summary>"X_LOD1", "X_LOD2"... next to node "X" (Megascans style: LOD0 carries no suffix), ordered by level.</summary>
        private static IEnumerable<Transform> LodSiblings(Transform source)
        {
            if (!source.parent || LodIndex(source.name) > 0) return Enumerable.Empty<Transform>();
            string stem = System.Text.RegularExpressions.Regex.Replace(source.name, @"_LOD0$", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return source.parent.Cast<Transform>()
                .Where(t => t != source && t.name.StartsWith(stem + "_LOD", StringComparison.OrdinalIgnoreCase) &&
                            LodIndex(t.name) > 0 && t.name.Length <= stem.Length + 6 &&
                            t.name.IndexOf("Billboard", StringComparison.OrdinalIgnoreCase) < 0 &&
                            t.GetComponentInChildren<Renderer>(true))
                .OrderBy(t => LodIndex(t.name));
        }

        private static int LodIndex(string name)
        {
            var match = System.Text.RegularExpressions.Regex.Match(name, @"_LOD(\d)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value[0] - '0' : -1;
        }

        private static string Sanitize(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return name.Replace(' ', '_');
        }
    }
}
