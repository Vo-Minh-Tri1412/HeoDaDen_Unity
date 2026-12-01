using System;
using MochiGrove.Environment.Integration;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MochiGrove.Environment.Editor
{
    public static class EnvironmentCourtyardVisual
    {
        public static void Apply(Transform parent, Vector2 site)
        {
            const int columns = 31, rows = 26;
            Vector2 centre = site + new Vector2(3, 15);
            var mesh = EnvironmentAssetFiles.CreateOnce(EnvironmentReadabilityAssets.Root + "/CourtyardSurface.asset", () =>
            {
                var vertices = new Vector3[columns * rows]; var uv = new Vector2[vertices.Length]; var colours = new Color[vertices.Length];
                var triangles = new int[(columns - 1) * (rows - 1) * 6];
                for (int z = 0; z < rows; ++z) for (int x = 0; x < columns; ++x)
                {
                    float px = (x - (columns - 1) * 0.5f) * 2, pz = (z - (rows - 1) * 0.5f) * 2; int index = z * columns + x;
                    vertices[index] = new Vector3(px, EnvironmentFixtureBuilder.Height(centre + new Vector2(px, pz)) + 0.025f, pz);
                    uv[index] = new Vector2(px, pz) / 2.51f; // Patch's real-world grass tile width, in metres.
                    float edge = Mathf.Min(x, columns - 1 - x, z, rows - 1 - z); colours[index] = new Color(1, 1, 1, Mathf.Clamp01(edge / 2));
                    if (x == columns - 1 || z == rows - 1) continue;
                    int t = (z * (columns - 1) + x) * 6;
                    triangles[t] = index; triangles[t + 1] = index + columns; triangles[t + 2] = index + 1;
                    triangles[t + 3] = index + 1; triangles[t + 4] = index + columns; triangles[t + 5] = index + columns + 1;
                }
                var value = new Mesh { name = "CourtyardSurface", vertices = vertices, uv = uv, colors = colours, triangles = triangles }; value.RecalculateNormals(); value.RecalculateBounds(); return value;
            });
            var material = EnvironmentAssetFiles.CreateOnce(EnvironmentReadabilityAssets.Root + "/CourtyardGrass.mat", () =>
            {
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit"); if (shader == null) throw new InvalidOperationException("URP particle vertex-colour shader required for the feathered visual overlay.");
                var value = new Material(shader) { name = "CourtyardGrass", renderQueue = 3000 };
                value.SetTexture("_BaseMap", EnvironmentReadabilityAssets.Load("Grass").GetTexture("_BaseMap")); value.SetColor("_BaseColor", Color.white);
                value.SetFloat("_Surface", 1); value.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); value.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                value.SetFloat("_ZWrite", 0); value.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); value.SetOverrideTag("RenderType", "Transparent"); return value;
            });
            var current = parent.Find("CourtyardVisualSurface");
            if (current == null) { current = new GameObject("CourtyardVisualSurface").transform; current.SetParent(parent, false); }
            current.position = new Vector3(centre.x, 0, centre.y); current.rotation = Quaternion.identity; current.gameObject.layer = 2;
            var filter = current.GetComponent<MeshFilter>(); if (filter == null) filter = current.gameObject.AddComponent<MeshFilter>(); filter.sharedMesh = mesh;
            var renderer = current.GetComponent<MeshRenderer>(); if (renderer == null) renderer = current.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material; renderer.shadowCastingMode = ShadowCastingMode.Off;
            var marker = current.GetComponent<EnvironmentExclusion>(); if (marker == null) marker = current.gameObject.AddComponent<EnvironmentExclusion>();
            EnvironmentAssetFiles.Edit(marker, s => s.FindProperty("reason").stringValue = "Visual grass overlay only. Ground matter/collision remain owned by the existing Terrain provider/collider.");
        }
    }
}
