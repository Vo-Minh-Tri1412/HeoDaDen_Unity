using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using MochiGrove.World.Runtime;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.World.Editor
{
    public static class TerrainAuthoringState
    {
        public static string StatePath(WorldImportSettings settings) =>
            "Docs/WorldIsland/Receipts/" + settings.Revision + "-authoring.json";

        public static string Fingerprint(WorldImportSettings settings, TerrainSurfacePalette palette, Vector2Int coordinate)
        {
            string cellName = TerrainCellBaker.CellName(coordinate);
            string dataPath = settings.GeneratedDirectory + "/Terrain/" + cellName + ".asset";
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(dataPath);
            if (data == null) throw new InvalidOperationException("TerrainData is missing: " + cellName);
            var inputs = new StringBuilder(AssetDatabase.GetAssetDependencyHash(dataPath).ToString());
            inputs.Append(AssetDatabase.GetAssetDependencyHash(TerrainCellBaker.ScenePath(settings, coordinate)));
            inputs.Append(AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(palette.TerrainMaterial)));
            foreach (var layer in data.terrainLayers)
            {
                string id = palette.Surfaces.FirstOrDefault(surface => surface.Template == layer)?.Id;
                if (id == null) id = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(layer));
                var template = palette.GetSurface(id).Template;
                inputs.Append(id).Append(AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(template)));
            }
            inputs.Append('|').Append(settings.ProxyResolution).Append('|').Append(settings.ProxyTextureResolution)
                .Append('|').Append(settings.ProxySkirtDepth.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(inputs.ToString()))).Replace("-", "");
        }

        public static bool IsChanged(WorldImportSettings settings, TerrainSurfacePalette palette, Vector2Int coordinate)
        {
            string path = StatePath(settings);
            if (!File.Exists(path)) return true; // Unknown synchronization state is explicit in the authoring UI.
            var state = JObject.Parse(File.ReadAllText(path));
            if ((int)state["schema"] != 1) throw new InvalidDataException("Unsupported authoring-state version.");
            string previous = (string)state["cells"]?[Key(coordinate)];
            return string.IsNullOrEmpty(previous) || previous != Fingerprint(settings, palette, coordinate);
        }

        public static void MarkApplied(WorldImportSettings settings, TerrainSurfacePalette palette, IEnumerable<Vector2Int> coordinates)
        {
            string path = StatePath(settings);
            var state = File.Exists(path) ? JObject.Parse(File.ReadAllText(path)) : new JObject { ["schema"] = 1, ["cells"] = new JObject() };
            if ((int)state["schema"] != 1) throw new InvalidDataException("Unsupported authoring-state version.");
            foreach (var coordinate in coordinates) state["cells"][Key(coordinate)] = Fingerprint(settings, palette, coordinate);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, state.ToString());
        }

        private static string Key(Vector2Int coordinate) => coordinate.x + "," + coordinate.y;
    }
}
