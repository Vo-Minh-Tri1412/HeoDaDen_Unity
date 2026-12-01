using System;
using System.IO;
using System.Linq;
using System.Text;
using MochiGrove.World.Runtime;
using MochiGrove.World.Runtime.BiomeCover;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace MochiGrove.World.Editor.BiomeCover
{
    public static partial class IslandBiomeBaker
    {
        private const string Meadow = Root + "/Meadow";
        internal const string MeadowScene = Meadow + "/River Terraces.unity";

        [MenuItem("MochiGrove/World Island/Open River Terraces sample")]
        private static void OpenMeadow()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(MeadowScene);
        }

        public static void BakeMeadowFromEnvironment()
        {
            string folder = System.Environment.GetEnvironmentVariable("MOCHI_BIOME_PROOF");
            var scene = EditorSceneManager.OpenScene(Source + "/WorldIsland.unity");
            var world = scene.GetRootGameObjects().Select(o => o.GetComponent<WorldStreamer>()).Single(o => o);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Meadow + "/MeadowValley.shader");
            if (!shader) throw new IOException("The terrace shader must be imported first.");
            var labels = new[] { "Soil and fields", "Ravine stone", "Leaf and crop", "Wood and shingles", "Irrigation water", "Waterfall" };
            var materials = labels.Select((label, slot) =>
            {
                var material = WorldAssetFiles.CreateOnce($"{Meadow}/{label}.mat", () => new Material(shader));
                material.SetFloat("_Surface", slot);
                EditorUtility.SetDirty(material);
                return material;
            }).ToArray();

            var terrainArt = new GameObject("River Terraces · landscape");
            var artPack = WorldAssetFiles.CreateOnce(Meadow + "/Terraces mesh bank.asset", ScriptableObject.CreateInstance<BiomeMeshCollection>);
            var existing = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(artPack)).OfType<Mesh>().ToDictionary(m => m.name);
            using (var reader = new BinaryReader(File.OpenRead(Path.Combine(folder, "willow.bin"))))
            {
                int sections = reader.ReadInt32();
                terrainArt.transform.position = new Vector3(799,reader.ReadSingle(),1625);
                for (int n = 0; n < sections; n++)
                {
                    string label = Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadInt32()));
                    int count = reader.ReadInt32();
                    int indexCount = reader.ReadInt32();
                    var xyz = new Vector3[count];
                    var colors = new Color32[count];
                    var faces = new int[indexCount];
                    for (int i = 0; i < count; i++)
                    {
                        xyz[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                        colors[i] = new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
                    }
                    for (int i = 0; i < faces.Length; i++) faces[i] = reader.ReadInt32();

                    if (!existing.TryGetValue(label, out var mesh))
                    {
                        mesh = new Mesh { name = label };
                        AssetDatabase.AddObjectToAsset(mesh, artPack);
                        existing.Add(label, mesh);
                    }
                    mesh.Clear();
                    mesh.indexFormat = count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
                    mesh.vertices = xyz;
                    mesh.colors32 = colors;
                    mesh.triangles = faces;
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    EditorUtility.SetDirty(mesh);

                    var chunk = new GameObject(label);
                    chunk.transform.SetParent(terrainArt.transform, false);
                    chunk.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = chunk.AddComponent<MeshRenderer>();
                    int material = label.StartsWith("Field floor") ? 0 : label.StartsWith("Ravine") || label.StartsWith("Stone") ? 1 :
                        label.StartsWith("Irrigation") ? 4 : label.StartsWith("Falls") ? 5 :
                        label.StartsWith("Oaks") || label.StartsWith("Footbridge") || label.StartsWith("Roof") ? 3 : 2;
                    renderer.sharedMaterial = materials[material];
                    if (material is 0 or 4 or 5 || label.StartsWith("Planted") || label.StartsWith("Bank flowers"))
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                    if (material is 0 or 1 || label.StartsWith("Footbridge"))
                        chunk.AddComponent<MeshCollider>().sharedMesh = mesh;
                }
            }

            var serializedWorld = new SerializedObject(world);
            var baseCatalog = (WorldCellCatalog)serializedWorld.FindProperty("catalog").objectReferenceValue;
            var proxies = (WorldDistantView)serializedWorld.FindProperty("distantView").objectReferenceValue;
            var definition = WorldAssetFiles.CreateOnce(Meadow + "/Terraces definition.asset", () => Object.Instantiate(baseCatalog.Definition));
            var settings = new SerializedObject(definition);
            settings.FindProperty("spawnXZ").vector2Value = new Vector2(828,1605);
            settings.ApplyModifiedPropertiesWithoutUndo();
            var catalog = WorldAssetFiles.CreateOnce(Meadow + "/Terraces catalog.asset", ScriptableObject.CreateInstance<WorldCellCatalog>);
            catalog.Configure(definition, baseCatalog.Cells.ToList());
            EditorUtility.SetDirty(catalog);
            world.Configure(catalog, world.Focus, proxies);
            world.Focus.rotation = Quaternion.Euler(0, -38, 0);

            RenderSettings.sun.transform.rotation = Quaternion.Euler(43, 118, 0);
            RenderSettings.sun.color = new Color(1f, .93f, .79f);
            RenderSettings.sun.intensity = 1.38f;
            RenderSettings.fogDensity = .00062f;
            RenderSettings.fogColor = new Color(.56f,.72f,.80f);
            var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/MochiGrove/World/BlueCorridor/Baked/Corridor sky.mat");
            if (sky) RenderSettings.skybox = sky;
            var camera = Camera.main.GetUniversalAdditionalCameraData();
            camera.renderPostProcessing = true;
            camera.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            if (!EditorSceneManager.SaveScene(scene, MeadowScene, true))
                throw new IOException("Could not save the meadow reference scene.");
            AssetDatabase.SaveAssets();
            Debug.Log($"MEADOW BAKE COMPLETE {terrainArt.transform.childCount} render sections.");
            EditorApplication.Exit(0);
        }
    }
}