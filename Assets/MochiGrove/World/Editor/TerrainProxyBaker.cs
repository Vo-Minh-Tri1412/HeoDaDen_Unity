using System;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.World.Editor
{
    public static class TerrainProxyBaker
    {
        public static string AssetPath(WorldImportSettings settings, Vector2Int cell, string extension) =>
            settings.GeneratedDirectory + "/Distant/" + TerrainCellBaker.CellName(cell) + extension;

        public static void Bake(WorldImportSettings settings, WorldCell cell)
        {
            var shader = cell.Terrain.materialTemplate ? cell.Terrain.materialTemplate.shader : null;
            if (!shader || (shader.name != "Universal Render Pipeline/Terrain/Lit" && shader.name != Ecosystem.EcosystemReactiveBake.TerrainShader))
                throw new InvalidOperationException("Distant albedo baker requires a URP Terrain Lit splat layout.");
            var data = cell.Terrain.terrainData;
            Mesh mesh = TerrainProxyMesh.Build(data, settings.ProxyResolution, settings.ProxySkirtDepth);
            Store(mesh, AssetPath(settings, cell.Coordinate, "_Mesh.asset"));
            var image = BakeAlbedo(data, settings.ProxyTextureResolution);
            Store(image, AssetPath(settings, cell.Coordinate, "_Albedo.asset"));
            var material = WorldAssetFiles.CreateOnce(AssetPath(settings, cell.Coordinate, ".mat"), () =>
                new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = data.name + "_Distant" });
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AssetPath(settings, cell.Coordinate, "_Albedo.asset")));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.12f);
            WorldAssetFiles.Save(material);
        }

        private static void Store<T>(T generated, string path) where T : UnityEngine.Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                WorldAssetFiles.EnsureFolder(System.IO.Path.GetDirectoryName(path));
                AssetDatabase.CreateAsset(generated, path);
            }
            else
            {
                EditorUtility.CopySerialized(generated, existing);
                UnityEngine.Object.DestroyImmediate(generated);
                WorldAssetFiles.Save(existing);
            }
        }

        public static Texture2D BakeAlbedo(TerrainData data, int resolution)
        {
            var layers = data.terrainLayers;
            int alphaSize = data.alphamapResolution;
            var weights = data.GetAlphamaps(0, 0, alphaSize, alphaSize);
            var pixels = new Color[resolution * resolution];
            using var sampler = new TerrainAlbedoSampler();
            for (int z = 0; z < resolution; z++)
                for (int x = 0; x < resolution; x++)
                {
                    float u = x / (float)(resolution - 1), v = z / (float)(resolution - 1);
                    float ax = u * (alphaSize - 1), az = v * (alphaSize - 1);
                    int x0 = (int)ax, z0 = (int)az, x1 = Mathf.Min(x0 + 1, alphaSize - 1), z1 = Mathf.Min(z0 + 1, alphaSize - 1);
                    Color colour = Color.black;
                    float total = 0;
                    for (int i = 0; i < layers.Length; i++)
                    {
                        float weight = Mathf.Lerp(Mathf.Lerp(weights[z0, x0, i], weights[z0, x1, i], ax - x0),
                            Mathf.Lerp(weights[z1, x0, i], weights[z1, x1, i], ax - x0), az - z0);
                        if (weight <= 0) continue;
                        colour += sampler.Sample(layers[i], u * data.size.x, v * data.size.z) * weight;
                        total += weight;
                    }
                    if (total <= 0) throw new InvalidOperationException("Distant terrain contains an unpainted texel.");
                    colour = (colour / total).gamma;
                    colour.a = 1;
                    pixels[z * resolution + x] = colour;
                }
            var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, true, false)
            { name = data.name + "_DistantAlbedo", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            texture.SetPixels(pixels); texture.Apply(true, false);
            return texture;
        }
    }
}
