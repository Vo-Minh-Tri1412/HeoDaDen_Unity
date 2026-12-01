using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace MochiGrove.World.Editor
{
    public static class WorldEcosystemReview
    {
        private const string Authoring = "Assets/MochiGrove/World/Authoring/v005";
        private const string Preview = Authoring + "/EcosystemReview";
        private const string Recipe = "SourceArt/WorldIsland/v005-layout";

        [MenuItem("MochiGrove/World Island/Build v005 ecosystem review scenes")]
        public static void Build()
        {
            var output = System.Environment.GetEnvironmentVariable("MOCHI_ECOSYSTEM_PROOF_DIR");
            if (Application.isBatchMode && (string.IsNullOrWhiteSpace(output) || !Path.IsPathRooted(output)))
                throw new InvalidOperationException("Set an absolute MOCHI_ECOSYSTEM_PROOF_DIR.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var settings = AssetDatabase.LoadAssetAtPath<WorldImportSettings>(Authoring + "/ImportSettings.asset");
            if (!settings || settings.Revision != "v005")
                throw new InvalidOperationException("Build the v005 terrain pilot first.");
            var source = WorldSourcePreparation.Load(settings);
            var definition = WorldIslandImporter.GetDefinition(settings, source);
            var palette = TerrainSurfaceAuthoring.GetPalette(source, Authoring);
            var views = JObject.Parse(File.ReadAllText(Recipe + "/EcosystemSamples.json"))["samples"];
            var models = File.ReadLines(Recipe + "/ModelBindings.csv").Skip(1).Select(line => line.Split(','))
                .ToDictionary(row => row[0], row => LoadModel(row[1]), StringComparer.Ordinal);
            var placements = File.ReadLines(Recipe + "/Placements.csv").Skip(1).Select(line => line.Split(',')).ToLookup(row => row[1]);
            if (output != null) Directory.CreateDirectory(output);

            foreach (JToken view in views)
            {
                string region = (string)view["region"];
                string scenePath = Preview + "/" + region + ".unity";
                if (File.Exists(scenePath))
                    throw new IOException("Existing review scene. Preserve it before rebuilding: " + scenePath);
                var rows = placements[region].ToArray();
                if (rows.Length == 0) throw new InvalidDataException("No native placements for " + region);
                var scales = view["layers"].ToDictionary(layer => (string)layer["name"], layer => (float)layer["previewHeightMetres"]);
                var center = new Vector3((float)view["centerXZ"][0], 0, (float)view["centerXZ"][1]);
                float radius = (float)view["halfWidthMetres"];
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var terrains = new Dictionary<Vector2Int, Terrain>();
                float canvas = radius + 40;
                if (!definition.TryGetCell(center - new Vector3(canvas, 0, canvas), out var minimum) ||
                    !definition.TryGetCell(center + new Vector3(canvas, 0, canvas), out var maximum))
                    throw new InvalidDataException("Ecosystem review crosses the island coordinate domain: " + region);
                for (int z = minimum.y; z <= maximum.y; z++)
                    for (int x = minimum.x; x <= maximum.x; x++)
                    {
                        var coord = new Vector2Int(x, z);
                        terrains.Add(coord, MakeTerrain(coord, source, definition.CellOrigin(coord),
                            (float)definition.CellSize, palette));
                    }
                var parent = new GameObject("Infinigen placement samples").transform;
                var bounds = new Dictionary<string, Bounds>(StringComparer.Ordinal);
                foreach (var row in rows)
                {
                    var position = new Vector3(Float(row[4]), 0, Float(row[6]));
                    if (!definition.TryGetCell(position, out var coordinate) || !terrains.TryGetValue(coordinate, out var terrain))
                        throw new InvalidDataException("Placement is outside its sampled terrain: " + row[0]);
                    position.y = terrain.transform.position.y + terrain.SampleHeight(position);
                    string asset = row[3];
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(models[asset], parent);
                    instance.name = row[0];
                    if (!bounds.TryGetValue(asset, out var modelBounds))
                    {
                        var renderers = instance.GetComponentsInChildren<Renderer>();
                        if (renderers.Length == 0) throw new InvalidDataException("Model has no renderer: " + asset);
                        modelBounds = renderers[0].bounds;
                        foreach (var renderer in renderers.Skip(1)) modelBounds.Encapsulate(renderer.bounds);
                        if (modelBounds.size.y <= .001f) throw new InvalidDataException("Model has invalid bounds: " + asset);
                        bounds.Add(asset, modelBounds);
                    }
                    var rotation = Quaternion.Euler(0, Float(row[7]), 0);
                    float scale = scales[row[2]] / modelBounds.size.y;
                    var foot = new Vector3(modelBounds.center.x, modelBounds.min.y, modelBounds.center.z);
                    instance.transform.localScale *= scale;
                    instance.transform.SetPositionAndRotation(position - rotation * (foot * scale), rotation);
                }
                definition.TryGetCell(center, out var centerCell);
                var centerTerrain = terrains[centerCell];
                center.y = centerTerrain.transform.position.y + centerTerrain.SampleHeight(center);
                var camera = SetupView(center, radius);
                WorldAssetFiles.EnsureFolder(Preview);
                if (!EditorSceneManager.SaveScene(scene, scenePath)) throw new IOException("Could not save " + scenePath);
                if (output != null) Capture(camera, Path.Combine(output, region + ".png"));
                Debug.Log($"[WorldEcosystemReview] {region}: {rows.Length} native placement origins, {bounds.Count} models.");
            }
        }

        private static Terrain MakeTerrain(Vector2Int coordinate, SourceRasterSet source, Vector3 origin,
            float size, Runtime.TerrainSurfacePalette palette)
        {
            string key = TerrainCellBaker.CellName(coordinate);
            string dataPath = Preview + "/Terrain/" + key + ".asset";
            var data = WorldAssetFiles.CreateOnce(dataPath, () => new TerrainData
            {
                heightmapResolution = source.CellResolution, alphamapResolution = 512,
                baseMapResolution = 512, size = new Vector3(size, source.HeightRange, size)
            });
            var used = source.UsedSurfaces(coordinate);
            data.SetHeights(0, 0, source.CellHeights(coordinate));
            data.terrainLayers = used.Select(i => TerrainSurfaceAuthoring.CellLayer(
                palette.GetSurface(source.Surfaces[i]), origin, Preview + "/Layers/" + key)).ToArray();
            data.SetAlphamaps(0, 0, source.CellAlphamaps(coordinate, data.alphamapResolution, used));
            WorldAssetFiles.Save(data);
            var ground = Terrain.CreateTerrainGameObject(data);
            ground.name = key;
            ground.transform.position = origin;
            var terrain = ground.GetComponent<Terrain>();
            terrain.drawInstanced = true;
            terrain.materialTemplate = palette.TerrainMaterial;
            return terrain;
        }

        private static Camera SetupView(Vector3 center, float radius)
        {
            var sun = new GameObject("Review daylight").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1, .93f, .8f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(46, -45, 0);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.64f, .75f, .93f);
            RenderSettings.ambientEquatorColor = new Color(.47f, .57f, .65f);
            RenderSettings.ambientGroundColor = new Color(.24f, .28f, .23f);
            var camera = new GameObject("Ecosystem review camera").AddComponent<Camera>();
            var offset = new Vector3(-.38f, 1.39f, -1.1f) * radius;
            camera.transform.SetPositionAndRotation(center + offset, Quaternion.LookRotation(-offset));
            camera.fieldOfView = 55;
            camera.farClipPlane = 7200;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.43f, .70f, .89f);
            return camera;
        }

        private static void Capture(Camera camera, string path)
        {
            var active = RenderTexture.active;
            var target = RenderTexture.GetTemporary(1600, 900, 24);
            var frame = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            try
            {
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request))
                    throw new InvalidOperationException("The active GPU cannot render the sample scene.");
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, frame.width, frame.height), 0, 0);
                frame.Apply();
                File.WriteAllBytes(path, frame.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(frame);
            }
        }

        private static float Float(string value) => float.Parse(value, CultureInfo.InvariantCulture);

        private static GameObject LoadModel(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path)
            ?? throw new FileNotFoundException("Could not import the staged model.", path);
    }
}
