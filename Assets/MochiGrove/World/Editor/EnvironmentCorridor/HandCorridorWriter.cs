using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MochiGrove.World.Editor.EnvironmentCorridor
{
    public static class HandCorridorWriter
    {
        private const string Corridor = "Assets/MochiGrove/World/BlueCorridor";
        private const string Output = Corridor + "/HandBuilt";
        private const string Preview = Output + "/Hand Built Corridor.unity";

        [MenuItem("MochiGrove/World Island/Open hand-built corridor")]
        private static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(Preview);
        }

        [MenuItem("MochiGrove/World Island/Bake hand-authored corridor layouts")]
        private static void BakeFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Bake();
        }

        public static void Bake()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before baking hand-authored layouts.");
            var input = new[] { "Snow", "Forest", "Plain" }.Select(name =>
            {
                var data = JsonUtility.FromJson<HandCorridorLayout>(File.ReadAllText($"{Output}/Authoring/{name}.json"));
                if (data?.biome != name || data.placements == null || data.placements.Length == 0)
                    throw new InvalidDataException("Invalid hand-authored layout for " + name);
                return data;
            }).ToArray();

            string route = File.ReadAllText(Corridor + "/Authoring/Route spine.json");
            string entries = Regex.Match(route, @"""points""\s*:\s*\[(.*?)\]\s*,\s*""reference""", RegexOptions.Singleline).Groups[1].Value;
            var points = Regex.Matches(entries, @"\[\s*(-?\d+(?:\.\d+)?)\s*,\s*(-?\d+(?:\.\d+)?)\s*\]")
                .Select(match => new Vector2(Parse(match.Groups[1].Value), Parse(match.Groups[2].Value))).ToArray();
            if (points.Length < 2) throw new InvalidDataException("Route spine is empty.");
            var stations = new float[points.Length];
            for (int i = 1; i < points.Length; i++) stations[i] = stations[i - 1] + Vector2.Distance(points[i - 1], points[i]);

            string assetFolder = Output + "/Baked";
            WorldAssetFiles.EnsureFolder(assetFolder);
            bool newScene = !File.Exists(Preview);
            var scene = EditorSceneManager.OpenScene(newScene ? Corridor + "/BlueCorridor.unity" : Preview);
            var definition = scene.GetRootGameObjects().Select(root => root.GetComponent<WorldStreamer>()).Single(streamer => streamer).Definition;
            var terrainCache = new Dictionary<Vector2Int, TerrainData>();
            foreach (var layout in input)
            {
                var root = new GameObject(layout.biome + " · hand-built");
                try
                {
                    var groups = new Dictionary<string, Transform>();
                    foreach (var item in layout.placements)
                    {
                        if (item == null || !(item.height > 0 && item.height < 40) || Mathf.Abs(item.across) < 2.7f ||
                            !float.IsFinite(item.yaw) || !float.IsFinite(item.sink) || !float.IsFinite(item.breadth))
                            throw new InvalidDataException("Invalid placement in " + layout.biome);
                        string group = string.IsNullOrWhiteSpace(item.group) ? "Dressing" : item.group;
                        if (!groups.TryGetValue(group, out var parent))
                        {
                            parent = new GameObject(group).transform;
                            parent.SetParent(root.transform, false);
                            groups.Add(group, parent);
                        }
                        Place(item, Ground(item.station, item.across), parent);
                    }
                    foreach (var plot in layout.plots ?? Array.Empty<HandCorridorPlot>())
                    {
                        var corners = plot.corners.Select(corner => Ground(corner.station, corner.across) + Vector3.up * corner.lift).ToArray();
                        BakePlot(plot, corners, root.transform, assetFolder);
                    }
                    string path = $"{assetFolder}/{layout.biome}.prefab";
                    var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                    if (!prefab) throw new IOException("Could not save " + path);
                    if (!scene.GetRootGameObjects().Any(node => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(node) == path))
                        PrefabUtility.InstantiatePrefab(prefab, scene);
                    Debug.Log($"HAND CORRIDOR {layout.biome}: {layout.placements.Length} explicit objects, {layout.plots?.Length ?? 0} field surfaces.");
                }
                finally { Object.DestroyImmediate(root); }
            }
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, Preview, newScene)) throw new IOException("Could not save the hand-built preview.");
            if (newScene) EditorSceneManager.OpenScene(Preview);

            Vector3 Ground(float station, float across)
            {
                if (!float.IsFinite(station) || !float.IsFinite(across) || station < 0 || station > stations[^1])
                    throw new InvalidDataException($"Invalid route position {station}, {across}.");
                int after = Array.BinarySearch(stations, station);
                if (after < 0) after = ~after;
                after = Mathf.Clamp(after, 1, stations.Length - 1);
                var edge = points[after] - points[after - 1];
                var forward = edge.normalized;
                var point = Vector2.Lerp(points[after - 1], points[after], Mathf.InverseLerp(stations[after - 1], stations[after], station))
                            + new Vector2(forward.y, -forward.x) * across;
                var world = new Vector3(point.x, 0, point.y);
                if (!definition.TryGetCell(world, out var cell)) throw new InvalidDataException("Placement is outside the island.");
                if (!terrainCache.TryGetValue(cell, out var data))
                {
                    data = AssetDatabase.LoadAssetAtPath<TerrainData>($"Assets/MochiGrove/World/Generated/v004/Terrain/Cell_{cell.x:00}_{cell.y:00}.asset");
                    if (!data) throw new InvalidDataException("Missing terrain cell " + cell);
                    terrainCache.Add(cell, data);
                }
                var origin = definition.CellOrigin(cell);
                world.y = origin.y + data.GetInterpolatedHeight((point.x - origin.x) / data.size.x, (point.y - origin.z) / data.size.z);
                return world;
            }
        }

        private static void Place(HandCorridorPlacement item, Vector3 basePosition, Transform parent)
        {
            float breadth = item.breadth > 0 ? item.breadth : 1;
            var position = basePosition - Vector3.up * item.sink;
            var rotation = Quaternion.Euler(0, item.yaw, 0);
            var material = string.IsNullOrEmpty(item.material) ? null : Required<Material>(item.material);
            if (!string.IsNullOrEmpty(item.mesh))
            {
                var mesh = AssetDatabase.LoadAllAssetsAtPath(item.asset).OfType<Mesh>().SingleOrDefault(candidate => candidate.name == item.mesh);
                if (!mesh || !material || mesh.bounds.size.y < .005f) throw new InvalidDataException("Invalid sample mesh " + item.mesh);
                var bounds = mesh.bounds;
                float scale = item.height / bounds.size.y;
                var instance = new GameObject(item.mesh).transform;
                instance.SetParent(parent, false);
                instance.SetPositionAndRotation(position, rotation);
                instance.localScale = new Vector3(scale * breadth, scale, scale * breadth);
                var model = new GameObject("Mesh");
                model.transform.SetParent(instance, false);
                model.transform.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                model.AddComponent<MeshFilter>().sharedMesh = mesh;
                model.AddComponent<MeshRenderer>().sharedMaterial = material;
                return;
            }

            var prefab = Required<GameObject>(item.asset);
            var copy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            var renderers = copy.GetComponentsInChildren<Renderer>();
            var lod = copy.GetComponent<LODGroup>();
            var main = lod && lod.lodCount > 0 ? lod.GetLODs()[0].renderers : renderers;
            if (main.Length == 0) throw new InvalidDataException("Prefab is missing visible geometry: " + item.asset);
            var measured = main[0].bounds;
            foreach (var renderer in main) measured.Encapsulate(renderer.bounds);
            if (measured.size.y < .005f) throw new InvalidDataException("Prefab is flat: " + item.asset);
            float factor = item.height / measured.size.y;
            float bottom = (copy.transform.position.y - measured.min.y) * factor;
            copy.transform.localScale = Vector3.Scale(copy.transform.localScale, new Vector3(factor * breadth, factor, factor * breadth));
            copy.transform.SetPositionAndRotation(position + Vector3.up * bottom, rotation);
            if (material)
                foreach (var renderer in renderers)
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
        }

        private static void BakePlot(HandCorridorPlot plot, Vector3[] corners, Transform parent, string output)
        {
            if (corners.Length != 4 || string.IsNullOrWhiteSpace(plot.id) || plot.id.Any(letter => !char.IsLetterOrDigit(letter) && letter != '-'))
                throw new InvalidDataException("A field needs a unique ID and four ordered corners.");
            var material = Required<Material>(plot.material);
            var center = corners.Aggregate(Vector3.zero, (sum, corner) => sum + corner) / corners.Length;
            var vertices = corners.Select(corner => corner - center).ToArray();
            int[] faces = Vector3.Cross(vertices[1] - vertices[0], vertices[2] - vertices[0]).y >= 0
                ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 };
            var color = ColorUtility.TryParseHtmlString(plot.color ?? "", out var supplied) ? (Color32)supplied : new Color32(163, 144, 81, 255);
            var mesh = WorldAssetFiles.CreateOnce($"{output}/Field {plot.id}.asset", () => new Mesh { name = plot.id });
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.colors32 = Enumerable.Repeat(color, vertices.Length).ToArray();
            mesh.triangles = faces;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var node = new GameObject(plot.id);
            node.transform.SetParent(parent, false);
            node.transform.position = center;
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static T Required<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset ? asset : throw new InvalidDataException("Missing existing authoring asset " + path);
        }

        private static float Parse(string value) => float.Parse(value, CultureInfo.InvariantCulture);
    }
}
