using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.World.Runtime.EnvironmentCorridor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MochiGrove.World.Editor.EnvironmentCorridor
{
    public static partial class CorridorBaker
    {
        private static CorridorPreviewMesh[] BakeCroppedDressing(string scopePath, string folder)
        {
            using var reader = new BinaryReader(File.OpenRead(scopePath));
            var lo = new Vector2Int(reader.ReadInt32(), reader.ReadInt32());
            int width = reader.ReadInt32(), height = reader.ReadInt32();
            if (width is < 2 or > 1024 || height is < 2 or > 1024 || reader.BaseStream.Length != 16L + width * height)
                throw new InvalidDataException("Invalid expansion footprint.");
            var coverage = reader.ReadBytes(width * height);
            var hi = lo + new Vector2Int(width - 1, height - 1);
            var replacements = new List<CorridorPreviewMesh>();
            string path = folder + "/Cropped dressing.asset";
            var pack = WorldAssetFiles.CreateOnce(path, ScriptableObject.CreateInstance<TimberlineMeshPack>);
            var previous = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToDictionary(mesh => mesh.name);
            var labels = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { Output }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (!prefab.name.StartsWith("Corridor ", StringComparison.Ordinal)) continue;
                foreach (Transform child in prefab.transform)
                {
                    if (!child.TryGetComponent<MeshFilter>(out var filter) || !child.TryGetComponent<MeshRenderer>(out var renderer) ||
                        !filter.sharedMesh || child.GetComponent<Collider>()) continue;
                    var bound = renderer.bounds;
                    if (bound.max.x < lo.x || bound.min.x > hi.x || bound.max.z < lo.y || bound.min.z > hi.y) continue;
                    var tokens = child.name.Split(' ');
                    if (tokens.Length != 3 || tokens[0] != prefab.name["Corridor ".Length..] ||
                        tokens[2] is not ("0" or "1" or "2" or "3" or "4" or "7")) continue;
                    byte threshold = tokens[2] is "0" or "7" ? (byte)248 : (byte)226;
                    var source = filter.sharedMesh;
                    var positions = source.vertices;
                    var triangles = source.triangles;
                    var inside = new bool[positions.Length];
                    for (int i = 0; i < positions.Length; i++)
                    {
                        var point = child.TransformPoint(positions[i]);
                        int x = Mathf.RoundToInt(point.x) - lo.x, z = Mathf.RoundToInt(point.z) - lo.y;
                        inside[i] = x >= 0 && x < width && z >= 0 && z < height && coverage[z * width + x] >= threshold;
                    }
                    if (!inside.Any(value => value)) continue;
                    var kept = new List<int>(triangles.Length);
                    for (int i = 0; i < triangles.Length; i += 3)
                    {
                        int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                        if (inside[a] && inside[b] && inside[c]) continue;
                        kept.Add(a);
                        kept.Add(b);
                        kept.Add(c);
                    }
                    if (kept.Count == triangles.Length) continue;
                    if (!labels.Add(child.name)) throw new InvalidDataException("Duplicate dressing mesh " + child.name);
                    if (!previous.TryGetValue(child.name, out var clipped))
                    {
                        clipped = new Mesh { name = child.name };
                        AssetDatabase.AddObjectToAsset(clipped, pack);
                    }
                    CompactDressing(source, positions, kept, clipped);
                    EditorUtility.SetDirty(clipped);
                    replacements.Add(new CorridorPreviewMesh(child.name, clipped));
                }
            }
            return replacements.ToArray();
        }

        private static void CompactDressing(Mesh source, Vector3[] positions, List<int> triangles, Mesh destination)
        {
            var normals = source.normals;
            var colors = source.colors32;
            var used = new Dictionary<int, int>();
            var compactPositions = new List<Vector3>();
            var compactNormals = new List<Vector3>();
            var compactColors = new List<Color32>();
            for (int i = 0; i < triangles.Count; i++)
            {
                int vertex = triangles[i];
                if (!used.TryGetValue(vertex, out int compact))
                {
                    compact = used.Count;
                    used.Add(vertex, compact);
                    compactPositions.Add(positions[vertex]);
                    compactNormals.Add(normals[vertex]);
                    compactColors.Add(colors[vertex]);
                }
                triangles[i] = compact;
            }
            destination.Clear();
            destination.indexFormat = used.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
            destination.SetVertices(compactPositions);
            destination.SetNormals(compactNormals);
            destination.SetColors(compactColors);
            destination.SetTriangles(triangles, 0);
        }
    }
}
