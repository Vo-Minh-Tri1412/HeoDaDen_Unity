using System;
using System.Collections.Generic;
using System.IO;
using MochiGrove.World.Runtime;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MochiGrove.World.Editor
{
    public static class WorldPilotValidation
    {
        [MenuItem("MochiGrove/World Island/3. Validate 2x2 pilot")]
        public static void ValidatePilot()
        {
            var settings = WorldAssetFiles.Settings();
            GeneratedAssetLedger.RequireUnchanged(settings.ReceiptPath);
            var source = WorldSourcePreparation.Load(settings);
            var definition = WorldIslandImporter.GetDefinition(settings, source);
            var opened = new List<Scene>();
            var cells = new Dictionary<Vector2Int, WorldCell>();
            float maxHeightError = 0, maxCollisionError = 0, maxSeamGap = 0;
            int rays = 0;
            try
            {
                for (int z = 3; z <= 4; z++)
                    for (int x = 3; x <= 4; x++)
                    {
                        var coordinate = new Vector2Int(x, z);
                        string path = TerrainCellBaker.ScenePath(settings, coordinate);
                        var scene = SceneManager.GetSceneByPath(path);
                        if (!scene.isLoaded)
                        {
                            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                            opened.Add(scene);
                        }
                        if (scene.isDirty) throw new InvalidOperationException("Save authored scene edits before source validation: " + path);
                        var cell = GetCell(scene);
                        if (!cell.CollisionReady) throw new InvalidOperationException("Missing TerrainCollider: " + path);
                        cells.Add(coordinate, cell);
                        var heights = cell.Terrain.terrainData.GetHeights(0, 0, source.CellResolution, source.CellResolution);
                        for (int rz = 0; rz < source.CellResolution; rz++)
                            for (int rx = 0; rx < source.CellResolution; rx++)
                            {
                                float expected = source.Elevation(x * 512 + rx, z * 512 + rz);
                                float actual = heights[rz, rx] * definition.HeightRange + cell.Terrain.transform.position.y;
                                maxHeightError = Mathf.Max(maxHeightError, Mathf.Abs(expected - actual));
                            }
                    }
                Connect(cells);
                Physics.SyncTransforms();
                foreach (var pair in cells)
                {
                    var cell = pair.Value;
                    Vector3 origin = cell.Terrain.transform.position;
                    for (int z = 16; z < 512; z += 32)
                        for (int x = 16; x < 512; x += 32)
                        {
                            var point = origin + new Vector3((float)(x * source.Spacing), definition.HeightRange + 20,
                                (float)(z * source.Spacing));
                            if (!cell.Collider.Raycast(new Ray(point, Vector3.down), out var hit, definition.HeightRange + 40))
                                throw new InvalidOperationException("Terrain collider ray missed at " + point);
                            float expected = source.Elevation(pair.Key.x * 512 + x, pair.Key.y * 512 + z);
                            maxCollisionError = Mathf.Max(maxCollisionError, Mathf.Abs(expected - hit.point.y));
                            rays++;
                        }
                    foreach (var offset in new[] { Vector2Int.right, Vector2Int.up })
                        if (cells.TryGetValue(pair.Key + offset, out var neighbour))
                            maxSeamGap = Mathf.Max(maxSeamGap, CheckEdge(cell, neighbour, offset));
                }
                if (maxHeightError > 0.15f || maxCollisionError > 0.15f || maxSeamGap > 0.002f)
                    throw new InvalidOperationException($"Pilot fidelity failed: height={maxHeightError}, collision={maxCollisionError}, seam={maxSeamGap}");
                string uvImage = settings.Revision == "v004" ? "pilot-uv-probe.png" : $"pilot-uv-{settings.Revision}.png";
                JObject uv = TerrainUvValidation.Validate(definition.CellSize, uvImage);
                var palette = TerrainSurfaceAuthoring.GetPalette(source, settings.AuthoringDirectory);
                var report = new JObject
                {
                    ["passed"] = true, ["sourceDigest"] = source.Digest,
                    ["generatedReceiptSha256"] = GeneratedAssetLedger.Hash(settings.ReceiptPath),
                    ["paletteDependencyHash"] = AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(palette)).ToString(),
                    ["editor"] = Application.unityVersion, ["cells"] = cells.Count, ["colliderRays"] = rays,
                    ["maximumHeightErrorMetres"] = maxHeightError, ["maximumCollisionErrorMetres"] = maxCollisionError,
                    ["maximumSeamGapMetres"] = maxSeamGap, ["texturePhase"] = uv
                };
                Directory.CreateDirectory("Docs/WorldIsland/Verification");
                File.WriteAllText(ReportPath(settings), report.ToString());
                Debug.Log("[WorldIsland] Pilot PASS " + report.ToString(Newtonsoft.Json.Formatting.None));
            }
            finally
            {
                foreach (var scene in opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        public static string ReportPath(WorldImportSettings settings) =>
            "Docs/WorldIsland/Verification/pilot-" + settings.Revision + ".json";

        public static WorldCell GetCell(Scene scene)
        {
            WorldCell found = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                var cell = root.GetComponent<WorldCell>();
                if (cell == null) continue;
                if (found != null) throw new InvalidDataException("Multiple cell owners in " + scene.path);
                found = cell;
            }
            if (found == null) throw new InvalidDataException("No cell owner in " + scene.path);
            return found;
        }

        public static void Connect(IReadOnlyDictionary<Vector2Int, WorldCell> cells)
        {
            foreach (var pair in cells)
            {
                cells.TryGetValue(pair.Key + Vector2Int.left, out var left);
                cells.TryGetValue(pair.Key + Vector2Int.up, out var top);
                cells.TryGetValue(pair.Key + Vector2Int.right, out var right);
                cells.TryGetValue(pair.Key + Vector2Int.down, out var bottom);
                pair.Value.Terrain.SetNeighbors(left?.Terrain, top?.Terrain, right?.Terrain, bottom?.Terrain);
            }
        }

        private static float CheckEdge(WorldCell a, WorldCell b, Vector2Int direction)
        {
            int end = a.Terrain.terrainData.heightmapResolution - 1;
            var ah = a.Terrain.terrainData.GetHeights(0, 0, end + 1, end + 1);
            var bh = b.Terrain.terrainData.GetHeights(0, 0, end + 1, end + 1);
            float error = 0;
            for (int i = 0; i <= end; i++)
            {
                float av = direction.x == 1 ? ah[i, end] : ah[end, i];
                float bv = direction.x == 1 ? bh[i, 0] : bh[0, i];
                error = Mathf.Max(error, Mathf.Abs(av - bv) * a.Terrain.terrainData.size.y);
            }
            var expected = a.Terrain.transform.position +
                new Vector3(direction.x * a.Terrain.terrainData.size.x, 0, direction.y * a.Terrain.terrainData.size.z);
            return Mathf.Max(error, Vector3.Distance(expected, b.Terrain.transform.position));
        }
    }
}
