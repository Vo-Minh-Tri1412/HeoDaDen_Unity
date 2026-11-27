using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        private static Material ForestMaterial(string name, string albedo, Color tint)
        {
            string path = ForestArt + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Required<Shader>(ForestRoot + "/Trail.shader")) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", Required<Texture2D>(albedo));
            material.SetColor("_Tint", tint);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void BakeForestSurfaces(ForestPilotTerrain field, GameObject[] roots, Vector2[][] paths,
            Vector2[] widths, Material trail)
        {
            for (int tile = 0; tile < roots.Length; ++tile)
            {
                bool west = tile == 0;
                var road = new ForestPilotMesh();
                for (int route = 0; route < paths.Length; ++route)
                {
                    Vector2[] samples = paths[route];
                    var span = widths[route];
                    ForestPilotVertex[] previous = null;
                    for (int i = 0; i < samples.Length; ++i)
                    {
                        Vector2 point = samples[i];
                        Vector2 direction = (samples[Math.Min(i+1, samples.Length-1)] - samples[Math.Max(i-1, 0)]).normalized;
                        Vector2 sideways = new Vector2(-direction.y, direction.x);
                        float endpointFade = Mathf.SmoothStep(0, 1, Mathf.Min(i, samples.Length - 1 - i) / 3f);
                        float width = span.x + span.y;
                        width *= Mathf.Lerp(.9f, 1.15f, ForestPilotTerrain.Noise(point, 15f, 81));
                        width *= Mathf.Lerp(.87f, 1.04f, Mathf.SmoothStep(0, 1, i / (samples.Length * .4f)));
                        var row = new ForestPilotVertex[7];
                        for (int x = 0; x < row.Length; ++x)
                        {
                            float band = (x - 3f) / 3f;
                            var p = point + sideways * (band * width);
                            float edge = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.34f, .99f, Mathf.Abs(band)));
                            var ground = field.Ground(p.x, p.y, out var normal);
                            float safety = Mathf.SmoothStep(0, 1, field.WaterDistance(p) / 1.4f) *
                                Mathf.SmoothStep(0, 1, (normal.y - .82f) / .125f);
                            float variation = Mathf.Lerp(.74f, .97f, ForestPilotTerrain.Noise(p, 4.5f, 82));
                            row[x] = new ForestPilotVertex(ground + Vector3.up * .035f, normal, endpointFade * edge * safety * variation);
                        }
                        if (previous != null)
                            for (int x = 1; x < row.Length; ++x)
                            {
                                road.AddClipped(previous[x-1], previous[x], row[x-1], field.Seam, west);
                                road.AddClipped(previous[x], row[x], row[x-1], field.Seam, west);
                            }
                        previous = row;
                    }
                }
                SurfaceNode(roots[tile].transform, "Dry path", road, trail, tile);

            }
        }

        private static void SurfaceNode(Transform parent, string label, ForestPilotMesh buffer, Material material, int tile)
        {
            var mesh = buffer.Build(label);
            if (mesh.vertexCount == 0) { UnityEngine.Object.DestroyImmediate(mesh); return; }
            string path = $"{ForestArt}/Cell_{tile+4:00}_06_{label}.asset";
            var stored = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (stored)
            {
                EditorUtility.CopySerialized(mesh, stored);
                UnityEngine.Object.DestroyImmediate(mesh);
                mesh = stored;
            }
            else AssetDatabase.CreateAsset(mesh, path);
            var node = new GameObject(label);
            node.transform.SetParent(parent, false);
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
