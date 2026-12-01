using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using MochiGrove.World.Runtime;
using MochiGrove.World.Runtime.BiomeCover;
using MochiGrove.World.Runtime.EnvironmentCorridor;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace MochiGrove.World.Editor.BiomeCover
{
    public static partial class IslandBiomeBaker
    {
        private const string Root = "Assets/MochiGrove/World/BiomeCover";
        private const string Baked = Root + "/Baked";
        private const string Source = "Assets/MochiGrove/World/Generated/v004";
        private const string ScenePath = Root + "/IslandBiomeCover.unity";

        [MenuItem("MochiGrove/World Island/Open biome cover")]
        private static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("MochiGrove/World Island/Bake biome cover")]
        private static void ChooseBakeFolder()
        {
            string path = EditorUtility.OpenFolderPanel("Select biome cover tile data", "", "");
            if (!string.IsNullOrWhiteSpace(path) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Bake(path);
        }

        public static void BakeFromEnvironment()
        {
            Bake(System.Environment.GetEnvironmentVariable("MOCHI_BIOME_BAKE"));
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        private static void Bake(string data)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !Directory.Exists(data))
                throw new InvalidOperationException("Select the output folder of BakeIslandBiomes.py.");
            var config = JsonUtility.FromJson<BiomeCoverSettings>(File.ReadAllText(Root + "/Profiles.json"));
            string[] cells = Directory.GetFiles(data, "Biome *.bytes").OrderBy(path => path, StringComparer.Ordinal).ToArray();
            if (cells.Length == 0) throw new InvalidDataException("Biome tile data is empty.");
            var scene = EditorSceneManager.OpenScene(Source + "/WorldIsland.unity");
            var world = scene.GetRootGameObjects().Select(root => root.GetComponent<WorldStreamer>()).Single(item => item);
            var details = CreateGrass();
            var pool = CreateTrees(out var treeIndices);
            var addressables = AddressableAssetSettingsDefaultObject.Settings;
            var group = addressables.FindGroup("WorldIsland_v004_BiomeCover") ?? addressables.CreateGroup(
                "WorldIsland_v004_BiomeCover", false, false, false, null,
                typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            var bundle = group.GetSchema<BundledAssetGroupSchema>();
            bundle.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackSeparately;
            bundle.BuildPath.SetVariableByName(addressables, AddressableAssetSettings.kLocalBuildPath);
            bundle.LoadPath.SetVariableByName(addressables, AddressableAssetSettings.kLocalLoadPath);
            WorldAssetFiles.Save(bundle);

            var entries = new List<CorridorCellArt>();
            var layers = new Dictionary<TerrainLayer, TerrainLayer>();
            foreach (string file in cells)
            {
                var id = Regex.Match(Path.GetFileName(file), @"^Biome (\d+)_(\d+)\.bytes$");
                if (!id.Success) throw new InvalidDataException("Invalid tile name: " + file);
                var cell = new Vector2Int(int.Parse(id.Groups[1].Value, CultureInfo.InvariantCulture),
                    int.Parse(id.Groups[2].Value, CultureInfo.InvariantCulture));
                if (cell.x >= world.Definition.CellsPerAxis || cell.y >= world.Definition.CellsPerAxis)
                    throw new InvalidDataException("Tile outside world: " + cell);

                var original = AssetDatabase.LoadAssetAtPath<TerrainData>($"{Source}/Terrain/Cell_{cell.x:00}_{cell.y:00}.asset");
                if (!original) throw new InvalidDataException("Missing terrain for tile " + cell);
                string terrainPath = $"{Baked}/Terrain {cell.x}_{cell.y}.asset";
                var terrain = WorldAssetFiles.CreateOnce(terrainPath, () => Object.Instantiate(original));
                EditorUtility.CopySerialized(original, terrain);
                terrain.name = $"Biome terrain {cell.x}_{cell.y}";
                terrain.terrainLayers = original.terrainLayers.Select(layer => PaintedLayer(layer, config.terrainLook, layers)).ToArray();
                terrain.treePrototypes = pool;
                terrain.SetDetailResolution(config.detailResolution, 16);
                terrain.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
                terrain.detailPrototypes = details;

                using (var reader = new BinaryReader(File.OpenRead(file)))
                {
                    if (reader.ReadUInt32() != 0x314D4F49) throw new InvalidDataException("Unrecognized tile format.");
                    int count = reader.ReadInt32();
                    if (count < 0 || count > 250000) throw new InvalidDataException("Unexpected instance count.");
                    var trees = new TreeInstance[count];
                    for (int i = 0; i < count; i++)
                    {
                        var position = new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                        float height = reader.ReadSingle(), width = reader.ReadSingle(), rotation = reader.ReadSingle();
                        int assetId = reader.ReadByte();
                        _ = reader.ReadByte();
                        if (!treeIndices.TryGetValue(assetId, out int prototype))
                            throw new InvalidDataException($"Undefined biome palette id {assetId}.");
                        trees[i] = new TreeInstance { position = position, heightScale = height, widthScale = width,
                            rotation = rotation * Mathf.Deg2Rad, prototypeIndex = prototype, color = Color.white, lightmapColor = Color.white };
                    }
                    terrain.SetTreeInstances(trees, true);
                    for (int layer = 0; layer < details.Length; layer++)
                    {
                        var cellsOfGrass = new int[config.detailResolution, config.detailResolution];
                        for (int z = 0; z < config.detailResolution; z++)
                        for (int x = 0; x < config.detailResolution; x++)
                            cellsOfGrass[z, x] = reader.ReadByte();
                        terrain.SetDetailLayer(0, 0, layer, cellsOfGrass);
                    }
                    if (reader.BaseStream.Position != reader.BaseStream.Length)
                        throw new InvalidDataException("Trailing data after grass layers in " + file);
                }
                EditorUtility.SetDirty(terrain);
                var node = new GameObject(terrain.name);
                node.AddComponent<BiomeTerrainBinding>().Configure(terrain);
                string prefabPath = $"{Baked}/Biome {cell.x}_{cell.y}.prefab";
                if (!PrefabUtility.SaveAsPrefabAsset(node, prefabPath))
                    throw new IOException("Could not save " + prefabPath);
                Object.DestroyImmediate(node);
                string guid = AssetDatabase.AssetPathToGUID(prefabPath);
                var address = addressables.CreateOrMoveEntry(guid, group);
                address.address = $"world-biome-cover/{cell.x}_{cell.y}";
                entries.Add(new CorridorCellArt(cell, guid));
                Debug.Log($"BIOME CELL {cell.x}/{cell.y}: {terrain.treeInstanceCount} objects");
            }

            world.gameObject.AddComponent<CorridorPresentation>().Configure(world, entries.ToArray());
            if (Camera.main)
            {
                var camera = Camera.main.GetUniversalAdditionalCameraData();
                camera.renderPostProcessing = true;
                camera.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            }
            if (!EditorSceneManager.SaveScene(scene, ScenePath, true)) throw new IOException("Failed to save biome survey.");
            WorldAssetFiles.Save(group);
            WorldAssetFiles.Save(addressables);
            AssetDatabase.SaveAssets();
            Debug.Log($"BIOME BAKE COMPLETE {entries.Count} tiles.");
        }

        private static TerrainLayer PaintedLayer(TerrainLayer source, BiomeTerrainLook[] profile, Dictionary<TerrainLayer,TerrainLayer> layers)
        {
            var rule = profile.FirstOrDefault(entry => source.name.IndexOf(entry.name, StringComparison.OrdinalIgnoreCase) >= 0);
            if (rule == null) return source;
            if (layers.TryGetValue(source, out var existing)) return existing;
            string key = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
            var result = WorldAssetFiles.CreateOnce($"{Baked}/Layer {rule.name} {key}.terrainlayer", () => Object.Instantiate(source));
            result.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(rule.albedo);
            result.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(rule.normal);
            if (!result.diffuseTexture || !result.normalMapTexture)
                throw new InvalidDataException($"Biome {rule.name} is missing the albedo or normal texture.");
            result.tileSize = new Vector2(rule.tileMetres, rule.tileMetres);
            // Preserve phase across v004 cells. The original layers encode their tile origin.
            result.tileOffset = source.tileOffset;
            result.smoothness = .04f;
            result.normalScale = .61f;
            EditorUtility.SetDirty(result);
            layers.Add(source, result);
            return result;
        }
    }
}
