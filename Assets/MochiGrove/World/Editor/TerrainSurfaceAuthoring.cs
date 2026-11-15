using System;
using System.Collections.Generic;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.World.Editor
{
    public static class TerrainSurfaceAuthoring
    {
        public static TerrainSurfacePalette GetPalette(SourceRasterSet source, string root)
        {
            string path = root + "/SurfacePalette.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TerrainSurfacePalette>(path);
            if (existing != null) { existing.Validate(); return existing; }
            var shader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (shader == null) throw new InvalidOperationException("URP Terrain Lit shader is unavailable.");
            var material = WorldAssetFiles.CreateOnce(root + "/Terrain.mat", () =>
            {
                var value = new Material(shader) { name = "IslandTerrain", enableInstancing = true };
                value.SetFloat("_EnableHeightBlend", 0);
                value.DisableKeyword("_TERRAIN_BLEND_HEIGHT");
                value.SetFloat("_EnableInstancedPerPixelNormal", 1);
                value.EnableKeyword("_TERRAIN_INSTANCED_PERPIXEL_NORMAL");
                return value;
            });
            // Review colours are diagnostic authoring defaults, not finished art.
            var reviewColours = new Dictionary<string, string>
            {
                ["Snow"] = "DCE8E9", ["Rock"] = "57544B", ["Arid"] = "A47B4B",
                ["Forest"] = "285038", ["Meadow"] = "8AA64D", ["Sand"] = "CFBF8C", ["Tundra"] = "86816A"
            };
            var surfaces = new List<TerrainSurfaceDefinition>();
            foreach (string id in source.Surfaces)
            {
                if (!reviewColours.TryGetValue(id, out string hex))
                    throw new InvalidOperationException("A reviewed initial colour is missing for " + id);
                ColorUtility.TryParseHtmlString("#" + hex, out Color colour);
                var texture = WorldAssetFiles.CreateOnce(root + "/Surfaces/" + id + "_Review.asset", () =>
                {
                    var value = new Texture2D(4, 4, TextureFormat.RGBA32, true, false) { name = id + "_Review", wrapMode = TextureWrapMode.Repeat };
                    var pixels = new Color[16];
                    for (int i = 0; i < pixels.Length; i++) pixels[i] = colour;
                    value.SetPixels(pixels); value.Apply(true, false);
                    return value;
                });
                var layer = WorldAssetFiles.CreateOnce(root + "/Surfaces/" + id + ".terrainlayer", () =>
                    new TerrainLayer { name = id, diffuseTexture = texture, tileSize = new Vector2(16, 16),
                        smoothness = 0.12f, smoothnessSource = TerrainLayerSmoothnessSource.ConstantOnly, metallic = 0 });
                surfaces.Add(new TerrainSurfaceDefinition(id, layer));
            }
            return WorldAssetFiles.CreateOnce(path, () =>
            {
                var palette = ScriptableObject.CreateInstance<TerrainSurfacePalette>();
                palette.Configure(material, surfaces);
                return palette;
            });
        }

        public static TerrainLayer CellLayer(TerrainSurfaceDefinition surface, Vector3 origin, string directory)
        {
            string path = directory + "/" + surface.Id + ".terrainlayer";
            var layer = WorldAssetFiles.CreateOnce(path, () => UnityEngine.Object.Instantiate(surface.Template));
            Apply(surface.Template, layer, origin);
            return layer;
        }

        public static void Apply(TerrainLayer template, TerrainLayer layer, Vector3 origin)
        {
            EditorUtility.CopySerialized(template, layer);
            layer.name = template.name;
            layer.tileOffset = template.tileOffset + new Vector2(origin.x, origin.z);
            WorldAssetFiles.Save(layer);
        }
    }
}
