using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        public const string Root = "Assets/MochiGrove/World/Generated/Ecosystem/Variants";
        public const string MaterialsRoot = "Assets/MochiGrove/World/Generated/Ecosystem/Materials";

        public readonly struct Variant
        {
            public readonly GameObject Prefab;
            public readonly float Height;
            public Variant(GameObject prefab, float height) { Prefab = prefab; Height = height; }
        }

        private readonly Dictionary<(GameObject, bool), Variant[]> cache = new Dictionary<(GameObject, bool), Variant[]>();

        public Variant[] Get(EcosystemSpecies species)
        {
            var key = (species.model, species.splitVariants);
            if (cache.TryGetValue(key, out var variants)) return variants;
            string modelPath = AssetDatabase.GetAssetPath(species.model);
            if (string.IsNullOrEmpty(modelPath)) throw new InvalidDataException("Species model is not an asset: " + species.model.name);
            string folder = Root + "/" + Sanitize(Path.GetFileNameWithoutExtension(modelPath));
            WorldAssetFiles.EnsureFolder(folder);

            var sources = new List<Transform>();
            if (species.splitVariants)
                foreach (Transform child in species.model.transform)
                    if (IsLod0OrPlain(child.name) && child.GetComponentInChildren<Renderer>(true))
                        sources.Add(child);
            // A single-variant file is imported with that variant as the model root: keep the whole model.
            bool split = sources.Count > 1;
            if (!split)
            {
                sources.Clear();
                sources.Add(species.model.transform);
            }

            variants = sources.Select(source => Build(source, folder, split)).ToArray();
            cache.Add(key, variants);
            return variants;
        }

        /// <summary>
        /// Terrain details need the mesh on the prototype root. Returns a single-mesh prefab next to the variant, or null
        /// when the variant is built from several meshes (such variants stay as placed instances).
        /// </summary>
        public GameObject DetailPrefab(Variant variant)
        {
            string path = AssetDatabase.GetAssetPath(variant.Prefab).Replace(".prefab", "_detail.prefab");
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing) return existing;
            var filters = variant.Prefab.GetComponentsInChildren<MeshFilter>(true);
            if (filters.Length != 1 || !filters[0].sharedMesh) return null;
            var source = filters[0].GetComponent<MeshRenderer>();
            if (!source) return null;
            // Ground-cover cards are lit like the ground: normals point up, so back faces of thin blades do not go black.
            string meshPath = path.Replace("_detail.prefab", "_detail_mesh.asset");
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (!mesh)
            {
                mesh = Object.Instantiate(filters[0].sharedMesh);
                mesh.name = Path.GetFileNameWithoutExtension(meshPath);
                mesh.normals = Enumerable.Repeat(Vector3.up, mesh.vertexCount).ToArray();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            try
            {
                root.AddComponent<MeshFilter>().sharedMesh = mesh;
                root.AddComponent<MeshRenderer>().sharedMaterials = source.sharedMaterials;
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
                if (!success) throw new IOException("Could not save detail prototype " + path);
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Variant Build(Transform source, string folder, bool split)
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
                    body.transform.localPosition = Vector3.zero;
                    body.transform.localRotation = source.localRotation;
                    body.transform.localScale = source.localScale;
                }
                else body.transform.localPosition = Vector3.zero;
                var bounds = Bounds(wrapper);
                body.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                foreach (var collider in wrapper.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
                foreach (var renderer in wrapper.GetComponentsInChildren<Renderer>(true))
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(FoliageMaterial).ToArray();
                var prefab = PrefabUtility.SaveAsPrefabAsset(wrapper, path, out bool success);
                if (!success || !prefab) throw new IOException("Could not save ecosystem variant " + path);
                return new Variant(prefab, bounds.size.y);
            }
            finally
            {
                Object.DestroyImmediate(wrapper);
            }
        }

        /// <summary>
        /// glTFast emits alpha-masked foliage with alpha-to-coverage, which only cuts leaves when MSAA is enabled
        /// (the project's URP assets run without MSAA, so leaf cards render solid), and alpha-blended grass, which
        /// casts no shadow and sorts badly. Disabling alpha-to-coverage on a copy does not survive saving (the material
        /// postprocessor re-derives it), so foliage is rebuilt on URP/Lit with alpha clipping, which falls back to a
        /// plain clip when MSAA is off. Opaque materials are returned unchanged.
        /// </summary>
        private static Material FoliageMaterial(Material source)
        {
            if (!source) return source;
            bool coverage = source.HasFloat("_AlphaToMask") && source.GetFloat("_AlphaToMask") > 0.5f;
            bool blended = source.HasFloat("_Surface") && source.GetFloat("_Surface") > 0.5f;
            var albedo = Texture(source, "baseColorTexture", "_BaseMap", "_MainTex");
            // Opaque-declared cards (e.g. grass_bermuda) need a much higher black share than mossy rock atlases.
            var cutout = CutoutFromBlackBackground(albedo, coverage || blended ? 0.3f : 0.6f);
            if (!coverage && !blended && !cutout) return source;

            string folder = MaterialsRoot;
            WorldAssetFiles.EnsureFolder(folder);
            string path = folder + "/" + Sanitize(source.name) + "_" + Hash(AssetDatabase.GetAssetPath(source)) + "_lit.mat";
            var lit = Shader.Find("MochiGrove/Foliage") ?? Shader.Find("Universal Render Pipeline/Lit")
                      ?? throw new InvalidOperationException("No foliage shader found.");
            var copy = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = !copy;
            if (created) copy = new Material(lit);
            copy.shader = lit;
            copy.name = source.name;
            copy.enableInstancing = true;
            var normal = Texture(source, "normalTexture", "_BumpMap");
            if (cutout) blended = false;
            copy.SetTexture("_BaseMap", cutout ? cutout : albedo);
            var tint = source.HasColor("baseColorFactor") ? source.GetColor("baseColorFactor") : Color.white;
            copy.SetColor("_BaseColor", new Color(tint.r, tint.g, tint.b, 1f));
            if (normal)
            {
                copy.SetTexture("_BumpMap", normal);
                copy.SetFloat("_BumpScale", source.HasFloat("normalTexture_scale") ? source.GetFloat("normalTexture_scale") : 1f);
                copy.EnableKeyword("_NORMALMAP");
            }
            float cutoff = cutout ? 0.5f : !blended && source.HasFloat("alphaCutoff") ? source.GetFloat("alphaCutoff") : 0.28f;
            copy.SetFloat("_Surface", 0f);
            copy.SetFloat("_AlphaClip", 1f);
            copy.SetFloat("_Cutoff", Mathf.Clamp(cutoff, 0.1f, 0.6f));
            copy.SetFloat("_Cull", 0f);
            copy.SetFloat("_Metallic", 0f);
            // Thin leaves are rough and scatter light; specular at grazing angles turned backlit canopies white.
            copy.SetFloat("_Smoothness", 0f);
            copy.SetFloat("_SpecularHighlights", 0f);
            copy.SetFloat("_EnvironmentReflections", 0f);
            if (copy.HasFloat("_Translucency"))
            {
                copy.SetFloat("_Wrap", 0.4f);
                copy.SetFloat("_Translucency", 0.55f);
                copy.SetColor("_TranslucencyColor", new Color(0.85f, 1f, 0.4f));
                copy.SetFloat("_AmbientBoost", 1.15f);
            }
            copy.EnableKeyword("_ALPHATEST_ON");
            copy.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            copy.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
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

        private static bool IsLod0OrPlain(string name)
        {
            int lod = name.LastIndexOf("_LOD", StringComparison.OrdinalIgnoreCase);
            return lod < 0 || name.EndsWith("_LOD0", StringComparison.OrdinalIgnoreCase);
        }

        private static string Sanitize(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return name.Replace(' ', '_');
        }
    }
}
