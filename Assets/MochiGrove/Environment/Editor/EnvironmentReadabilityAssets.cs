using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MochiGrove.Environment.Editor
{
    public static class EnvironmentReadabilityAssets
    {
        public const string Root = EnvironmentAssetFiles.Authoring + "/Readability";
        public const string Textures = "Assets/ThirdParty/Patch/EnvironmentMaterials/";
        public static void Prepare()
        {
            EnvironmentAssetFiles.Folder(Root);
            Surface("Grass", "grass_ground_baseColor.jpg", 0.08f, 0);
            Surface("Wood", "fine_grained_wood_baseColor.jpg", 0.2f, 0);
            Surface("Metal", "metal_plate_02_baseColor.jpg", 0.6f, 0.8f);
            Surface("Rock", "rock_06_baseColor.jpg", 0.12f, 0);
            Solid("LiquidWater", new Color(0.12f, 0.6f, 0.82f), 0.88f);
            Solid("FrozenWater", new Color(0.82f, 0.95f, 1), 0.35f);
            Unlit("FrostCore", new Color(0.72f, 0.96f, 1));
            Unlit("FrostTrail", new Color(0.12f, 0.8f, 1));
            EnvironmentAssetFiles.CreateOnce(Root + "/FrostBurst.mat", () =>
            {
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit"); if (shader == null) throw new InvalidOperationException("URP particle shader required for mesh particles.");
                var material = new Material(shader) { name = "FrostBurst" }; material.SetColor("_BaseColor", new Color(0.8f, 0.97f, 1)); return material;
            });
            Unlit("PreviewClear", new Color(0.2f, 1, 1));
            Unlit("PreviewBlocked", new Color(1, 0.25f, 0.1f));
            Projectile(); AssetDatabase.SaveAssets();
        }
        public static Material Load(string name) => AssetDatabase.LoadAssetAtPath<Material>(Root + "/" + name + ".mat") ?? throw new InvalidOperationException("Readability material missing: " + name);
        private static Material Surface(string name, string textureFile, float smoothness, float metallic)
        {
            string texturePath = Textures + textureFile;
            if (!File.Exists(texturePath)) throw new InvalidOperationException("Verify Patch texture/license receipt before authoring: " + texturePath);
            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Texture importer required.");
            importer.sRGBTexture = true; importer.mipmapEnabled = true; importer.wrapMode = TextureWrapMode.Repeat;
            importer.maxTextureSize = 1024; importer.textureCompression = TextureImporterCompression.Compressed; importer.SaveAndReimport();
            return EnvironmentAssetFiles.CreateOnce(Root + "/" + name + ".mat", () =>
            {
                var value = Lit(name, Color.white, smoothness); value.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
                value.SetFloat("_Metallic", metallic); return value;
            });
        }
        private static Material Solid(string name, Color color, float smoothness) => EnvironmentAssetFiles.CreateOnce(Root + "/" + name + ".mat", () => Lit(name, color, smoothness));
        private static Material Lit(string name, Color color, float smoothness)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit"); if (shader == null) throw new InvalidOperationException("URP Lit required.");
            var material = new Material(shader) { name = name }; material.SetColor("_BaseColor", color); material.SetFloat("_Smoothness", smoothness); return material;
        }
        private static Material Unlit(string name, Color color) => EnvironmentAssetFiles.CreateOnce(Root + "/" + name + ".mat", () =>
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit"); if (shader == null) throw new InvalidOperationException("URP Unlit required.");
            var material = new Material(shader) { name = name }; material.SetColor("_BaseColor", color); return material;
        });
        public static GameObject Projectile()
        {
            string path = Root + "/FrostProjectile.prefab"; var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (existing != null) return existing;
            if (File.Exists(path)) throw new InvalidOperationException("Preserve incompatible projectile asset.");
            var root = new GameObject("FrostProjectile"); root.SetActive(false);
            try
            {
                var core = GameObject.CreatePrimitive(PrimitiveType.Sphere); core.name = "VisibleFrostCore"; core.transform.SetParent(root.transform, false);
                core.transform.localScale = new Vector3(0.45f, 0.45f, 0.7f); UnityEngine.Object.DestroyImmediate(core.GetComponent<Collider>());
                core.GetComponent<Renderer>().sharedMaterial = Load("FrostCore");
                var trail = root.AddComponent<TrailRenderer>(); trail.sharedMaterial = Load("FrostTrail"); trail.time = 0.45f;
                trail.minVertexDistance = 0.04f; trail.startWidth = 0.24f; trail.endWidth = 0.01f;
                trail.numCapVertices = 4; trail.numCornerVertices = 4; trail.alignment = LineAlignment.View;
                trail.shadowCastingMode = ShadowCastingMode.Off; trail.receiveShadows = false;
                trail.startColor = Color.white; trail.endColor = new Color(0.1f, 0.7f, 1);
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
