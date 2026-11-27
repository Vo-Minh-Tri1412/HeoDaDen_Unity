using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.TitanMission.Integration;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        private const string LandscapeFolder = ForestArt + "/Terrain";
        private static readonly Vector2Int[] ForestTileCoordinates = { new(4, 6), new(5, 6) };

        private static WorldCellCatalog SourceForestCatalog() =>
            Required<WorldCellCatalog>("Assets/MochiGrove/World/Generated/v004/CellCatalog.asset");

        private static ForestPilotTerrain BakeHeightVariants(IslandDefinition island, Transform water, Vector2[][] trail,
            Vector2[] pinned)
        {
            if (!AssetDatabase.IsValidFolder(LandscapeFolder)) AssetDatabase.CreateFolder(ForestArt, "Terrain");
            var source = new ForestPilotTerrain(island, water);
            var tiles = new TerrainData[2];
            var report = new List<string> { "tile,resolution,changed_samples,min_offset_m,max_offset_m" };
            int resolution = island.CellResolution;
            float minimum = 0, maximum = 0;
            for (int tile = 0; tile < 2; ++tile)
            {
                var coordinate = ForestTileCoordinates[tile];
                var original = source.Data(tile);
                string path = $"{LandscapeFolder}/Cell_{coordinate.x:00}_{coordinate.y:00}.asset";
                var terrain = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
                if (!terrain)
                {
                    terrain = Object.Instantiate(original);
                    terrain.name = $"Forest landscape {coordinate.x:00}_{coordinate.y:00}";
                    AssetDatabase.CreateAsset(terrain, path);
                }

                tiles[tile] = terrain;
                var shape = original.GetHeights(0, 0, resolution, resolution);
                Vector3 first = island.CellOrigin(new Vector2Int(4, 6));
                int changed = 0;
                float low = 0, high = 0;
                for (int z = 0; z < resolution; ++z)
                    for (int x = 0; x < resolution; ++x)
                    {
                        // One integer lattice from the west tile produces the same XZ on both sides of the seam.
                        var point = new Vector2((float)(first.x + ((tile * (resolution - 1)) + x) * island.SampleSpacing),
                            (float)(first.z + z * island.SampleSpacing));
                        float envelope = HeightEnvelope(point);
                        if (envelope <= 0) continue;
                        float pinDistance = float.PositiveInfinity;
                        foreach (var pin in pinned) pinDistance = Mathf.Min(pinDistance, Vector2.Distance(pin, point));
                        float locked = Smooth(pinDistance, 9, 24) * Smooth(source.WaterDistance(point), 8, 25);
                        if (locked <= 0) continue;

                        float route = Mathf.Min(Distance(point, trail), Distance(point, OpenRoutes));
                        float routeWeight = Mathf.Lerp(.22f, 1, Smooth(route, 2.5f, 10));
                        float medium = (ForestPilotTerrain.Noise(point, 34, 127) - .5f) * 3.8f;
                        float fine = (ForestPilotTerrain.Noise(point, 13, 131) - .5f) * .76f;
                        float broad = (ForestPilotTerrain.Noise(point, 76, 121) - .5f) * 5.4f;
                        float shelf = Rise(point, new Vector2(1960,4789), new Vector2(45,27)) * 5.0f +
                            Rise(point, new Vector2(2162,4855), new Vector2(48,32)) * 5.8f +
                            Rise(point, new Vector2(1954,4711), new Vector2(35,22)) * 3.0f +
                            Rise(point, new Vector2(2102,4904), new Vector2(51,34)) * 3.6f;
                        float hollow = Rise(point, new Vector2(2008,4819), new Vector2(31,23)) * 1.9f +
                            Rise(point, new Vector2(2078,4726), new Vector2(34,40)) * 1.3f;
                        float displacement = envelope * locked * routeWeight *
                            Mathf.Clamp(broad + medium + fine + shelf - hollow, -3.0f, 6.0f);
                        if (Mathf.Abs(displacement) >= .028f) changed++;
                        low = Mathf.Min(low, displacement);
                        high = Mathf.Max(high, displacement);
                        shape[z,x] += displacement / terrain.size.y;
                    }
                minimum = Mathf.Min(minimum, low);
                maximum = Mathf.Max(maximum, high);
                terrain.SetHeights(0, 0, shape);
                StampForestLayers(source.Data(tile), terrain, Xz(island.CellOrigin(coordinate)), coordinate);
                terrain.SyncHeightmap();
                EditorUtility.SetDirty(terrain);
                report.Add(FormattableString.Invariant($"{coordinate.x:00}_{coordinate.y:00},{resolution},{changed},{low:F4},{high:F4}"));
            }

            var edgeWest = tiles[0].GetHeights(resolution - 1, 0, 1, resolution);
            var edgeEast = tiles[1].GetHeights(0, 0, 1, resolution);
            float seam = 0;
            for (int z = 0; z < resolution; ++z)
                seam = Mathf.Max(seam, Mathf.Abs(edgeWest[z,0] - edgeEast[z,0]) * tiles[0].size.y);
            if (seam > .05f || maximum - minimum < 1)
                throw new InvalidOperationException($"Forest height grid failed: seam {seam:F4} m, total relief {maximum-minimum:F2} m.");
            report.Add(FormattableString.Invariant($"seam_max_m,{seam:F5}"));
            var receipt = System.Environment.GetEnvironmentVariable("MOCHI_FOREST_TERRAIN_RECEIPT");
            if (!string.IsNullOrEmpty(receipt)) File.WriteAllLines(receipt, report);

            var landscape = new ForestPilotTerrain(island, water, tiles);
            foreach (var pin in pinned)
                if (Mathf.Abs(landscape.Ground(pin).y - source.Ground(pin).y) > .05f)
                    throw new InvalidOperationException("An authored gameplay support moved at " + pin);
            return landscape;
        }

        private static Vector2 Xz(Vector3 value) => new(value.x, value.z);

        private static float Smooth(float value, float start, float finish) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, finish, value));

        private static float Rise(Vector2 point, Vector2 center, Vector2 radius) =>
            1 - Smooth(((point - center) / radius).magnitude, .08f, 1);

        private static float HeightEnvelope(Vector2 point)
        {
            return Smooth(point.x, 1715, 1875) * (1 - Smooth(point.x, 2275, 2460)) *
                   Smooth(point.y, 4435, 4610) * (1 - Smooth(point.y, 4975, 5180));
        }

        private static float SnowCover(Vector2 point, float normalY)
        {
            float drift = (ForestPilotTerrain.Noise(point, 65, 58) - .5f) * 44;
            float shower = (ForestPilotTerrain.Noise(point, 23, 59) - .5f) * 12;
            float snow = Smooth(point.y + drift + shower, 4809, 4892);
            return snow * Mathf.Lerp(.52f, 1, Smooth(normalY, .81f, .97f));
        }

        private static void StampForestLayers(TerrainData original, TerrainData edited, Vector2 at, Vector2Int cell)
        {
            var layers = original.terrainLayers;
            for (int i = 0; i < layers.Length; i++)
            {
                string name = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(layers[i]));
                string template = name is "Snow" or "Rock" or "Meadow" ? V004 + "/" + name + ".terrainlayer" : null;
                if (template == null && name is not ("Tundra" or "Forest")) continue;
                string path = $"{LandscapeFolder}/Cell_{cell.x:00}_{cell.y:00}_{name}.terrainlayer";
                var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
                var definition = template == null ? layers[i] : Required<TerrainLayer>(template);
                if (layer) EditorUtility.CopySerialized(definition, layer);
                else
                {
                    layer = Object.Instantiate(definition);
                    AssetDatabase.CreateAsset(layer, path);
                }
                layer.name = name;
                layer.tileOffset = at;
                if (name == "Tundra")
                {
                    layer.diffuseTexture = Required<Texture2D>(Textures + "MeadowSoil_Albedo.png");
                    layer.normalMapTexture = Required<Texture2D>(Textures + "MeadowSoil_Normal.png");
                    layer.tileSize = Vector2.one * 5.9f;
                    layer.normalScale = .34f;
                }
                if (name == "Forest")
                {
                    layer.diffuseTexture = Required<Texture2D>(Textures + "MeadowGrass_Albedo.png");
                    layer.normalMapTexture = Required<Texture2D>(Textures + "MeadowGrass_Normal.png");
                    layer.tileSize = Vector2.one * 7.5f;
                    layer.diffuseRemapMax = new Vector4(.52f, .70f, .54f, 1);
                }
                if (name == "Meadow") layer.diffuseRemapMax = new Vector4(.87f, 1.04f, .82f, 1);
                EditorUtility.SetDirty(layer);
                layers[i] = layer;
            }
            edited.terrainLayers = layers;
        }

        private static void PaintForestLand(ForestPilotTerrain source, ForestPilotTerrain landscape, Vector2[][] trail, IslandDefinition island)
        {
            for (int tile = 0; tile < 2; ++tile)
            {
                var data = landscape.Data(tile);
                var old = source.Data(tile);
                var bounds = island.CellBounds(ForestTileCoordinates[tile]);
                var blend = old.GetAlphamaps(0, 0, old.alphamapWidth, old.alphamapHeight);
                var names = old.terrainLayers.Select(layer => Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(layer))).ToArray();
                var origins = Xz(bounds.min);
                for (int z = 0; z < data.alphamapHeight; ++z)
                    for (int x = 0; x < data.alphamapWidth; ++x)
                    {
                        float u = (float)x / (data.alphamapWidth-1);
                        float v = (float)z / (data.alphamapHeight-1);
                        var point = origins + new Vector2(u * data.size.x, v * data.size.z);
                        float envelope = HeightEnvelope(point);
                        if (envelope <= 0) continue;
                        var normal = data.GetInterpolatedNormal(u, v);
                        if ((tile == 0 && x == data.alphamapWidth-1) || (tile == 1 && x == 0))
                            landscape.Ground(landscape.Seam,point.y,out normal);
                        float heightAboveWater = data.GetInterpolatedHeight(u,v) + bounds.min.y - landscape.WaterHeight;
                        float wet = (1 - Smooth(landscape.ShoreDistance(point), .55f, 5.3f)) *
                            (1 - Smooth(heightAboveWater,.22f,1.25f)) *
                            Mathf.Lerp(.69f,.97f,ForestPilotTerrain.Noise(point,8,75));
                        float trailWear = 1 - Smooth(Distance(point, trail), 1.0f, 4.7f);
                        float weathering = ForestPilotTerrain.Noise(point, 19f, 77);
                        float rock = Mathf.Clamp01((1 - Smooth(normal.y, .83f, .974f)) *
                            (.55f + .45f * weathering) + (1 - Smooth(weathering, .105f, .32f)) * .31f);
                        float snow = SnowCover(point, normal.y) * (1 - .84f * wet) * (1 - .58f * trailWear) * (1 - rock);
                        float soil = (1-rock-snow) * Mathf.Clamp01(wet * .82f + trailWear*.81f + Mathf.Pow(weathering, 5) * .45f);
                        float canopy = Smooth(ForestCore(point), .12f, .79f) * (1 - .86f * trailWear);
                        float forest = (1-rock-snow-soil) *
                            Mathf.Lerp(ForestPilotTerrain.Noise(point, 40, 34) * .47f, .93f, canopy);
                        float grass = Mathf.Max(0, 1-rock-snow-soil-forest);
                        for (int layer = 0; layer < names.Length; ++layer)
                        {
                            float weight = names[layer] switch
                            {
                                "Snow" => snow,
                                "Rock" => rock,
                                "Tundra" => soil,
                                "Forest" => forest,
                                "Meadow" => grass,
                                _ => 0
                            };
                            blend[z, x, layer] = Mathf.Lerp(blend[z,x,layer], weight, envelope);
                        }
                    }
                data.SetAlphamaps(0, 0, blend);
                EditorUtility.SetDirty(data);
            }
        }

        private static WorldCellCatalog RegisterLandscapeScenes(ForestPilotTerrain landscape, WorldCellCatalog original)
        {
            var config = AddressableAssetSettingsDefaultObject.GetSettings(false);
            if (config == null) throw new InvalidOperationException("The v004 Addressables catalog is required.");
            var sceneGroup = config.FindGroup("ForestPilot_Terrain") ??
                config.CreateGroup("ForestPilot_Terrain", false, false, false, null,
                    typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            var schema = sceneGroup.GetSchema<BundledAssetGroupSchema>();
            schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackSeparately;
            schema.BuildPath.SetVariableByName(config, AddressableAssetSettings.kLocalBuildPath);
            schema.LoadPath.SetVariableByName(config, AddressableAssetSettings.kLocalLoadPath);
            EditorUtility.SetDirty(schema);

            var entries = original.Cells.ToList();
            Scene parent = SceneManager.GetActiveScene();
            for (int tile = 0; tile < 2; ++tile)
            {
                var coordinate = ForestTileCoordinates[tile];
                string originalScene = $"Assets/MochiGrove/World/Generated/v004/Cells/Cell_{coordinate.x:00}_{coordinate.y:00}.unity";
                string path = $"{LandscapeFolder}/Cell_{coordinate.x:00}_{coordinate.y:00}_Pilot.unity";
                if (!File.Exists(path) && !AssetDatabase.CopyAsset(originalScene, path))
                    throw new IOException("Could not fork the canonical terrain scene.");
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    var cell = scene.GetRootGameObjects().Select(node => node.GetComponent<WorldCell>()).Single(node => node);
                    var data = landscape.Data(tile);
                    cell.Terrain.terrainData = data;
                    cell.Collider.terrainData = data;
                    cell.Terrain.heightmapPixelError = 1.5f;
                    cell.Terrain.detailObjectDistance = 67;
                    cell.Terrain.detailObjectDensity = 1;
                    cell.Terrain.treeDistance = 440;
                    cell.Terrain.treeBillboardDistance = 335;
                    cell.Terrain.treeCrossFadeLength = 25;
                    cell.Terrain.treeMaximumFullLODCount = 750;
                    cell.Terrain.basemapDistance = 340;
                    if (!cell.CollisionReady || !EditorSceneManager.SaveScene(scene))
                        throw new InvalidOperationException("Pilot terrain must share its data with its collider.");
                }
                finally
                {
                    EditorSceneManager.CloseScene(scene, true);
                    SceneManager.SetActiveScene(parent);
                }
                string guid = AssetDatabase.AssetPathToGUID(path);
                int index = entries.FindIndex(entry => entry.Coordinate == coordinate);
                if (index < 0) throw new InvalidOperationException("The original cell is missing.");
                var current = entries[index];
                entries[index] = new WorldCellEntry(current.Id, current.Coordinate, current.Bounds, guid);
                var registered = config.CreateOrMoveEntry(guid, sceneGroup);
                registered.address = $"forest-pilot/terrain/{coordinate.x:00}_{coordinate.y:00}";
            }
            string catalogPath = LandscapeFolder + "/ForestPilotCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<WorldCellCatalog>(catalogPath);
            if (!catalog)
            {
                catalog = ScriptableObject.CreateInstance<WorldCellCatalog>();
                AssetDatabase.CreateAsset(catalog, catalogPath);
            }
            catalog.Configure(original.Definition, entries);
            catalog.Validate();
            EditorUtility.SetDirty(catalog);
            EditorUtility.SetDirty(config);
            EditorUtility.SetDirty(sceneGroup);
            return catalog;
        }
    }
}
