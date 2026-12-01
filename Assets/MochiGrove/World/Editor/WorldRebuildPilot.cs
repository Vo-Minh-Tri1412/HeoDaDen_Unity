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
    public static class WorldRebuildPilot
    {
        private const string Revision = "v005";
        private const string Authoring = "Assets/MochiGrove/World/Authoring/" + Revision;
        private const string ProviderAssets = "Assets/ThirdParty/RealisticEnvironment";
        private const string SettingsPath = Authoring + "/ImportSettings.asset";

        [MenuItem("MochiGrove/World Island/Build v005 terrain pilot")]
        public static void Build()
        {
            if (Application.isBatchMode && string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                EditorSceneManager.OpenScene("Assets/MochiGrove/World/Generated/v004/WorldIsland.unity");
            var settings = WorldAssetFiles.CreateOnce(SettingsPath, CreateSettings);
            var previous = Selection.activeObject;
            try
            {
                Selection.activeObject = settings;
                InitializePalette(settings);
                WorldIslandImporter.BuildPilot();
                WorldPilotValidation.ValidatePilot();
            }
            finally
            {
                Selection.activeObject = previous;
            }
        }

        private static WorldImportSettings CreateSettings()
        {
            var settings = ScriptableObject.CreateInstance<WorldImportSettings>();
            var fields = new SerializedObject(settings);
            fields.FindProperty("revision").stringValue = Revision;
            fields.FindProperty("sourceDirectory").stringValue = "SourceArt/WorldIsland/" + Revision;
            fields.FindProperty("cacheDirectory").stringValue = "Library/WorldIslandSource/" + Revision;
            fields.FindProperty("generatedDirectory").stringValue = "Assets/MochiGrove/World/Generated/" + Revision;
            fields.ApplyModifiedPropertiesWithoutUndo();
            return settings;
        }

        private static void InitializePalette(WorldImportSettings settings)
        {
            var path = Authoring + "/SurfacePalette.asset";
            if (AssetDatabase.LoadAssetAtPath<TerrainSurfacePalette>(path)) return;
            var source = WorldSourcePreparation.Load(settings);
            var rows = JArray.Parse(File.ReadAllText("SourceArt/WorldIsland/v005-layout/SurfaceSources.json"));
            var assigned = new Dictionary<string, TerrainLayer>(StringComparer.Ordinal);
            foreach (JToken row in rows)
            {
                string id = (string)row["surface"];
                string vendor = ProviderAssets + "/" + (string)row["sourceId"] + "/";
                var albedo = ConfigureTexture(vendor + (string)row["albedo"], false);
                var normal = ConfigureTexture(vendor + (string)row["normal"], true);
                float tile = (float)row["tileMetres"];
                var layer = WorldAssetFiles.CreateOnce(Authoring + "/Surfaces/" + id + ".terrainlayer", () =>
                    new TerrainLayer { name = id, diffuseTexture = albedo, normalMapTexture = normal,
                        tileSize = Vector2.one * tile, smoothness = .12f,
                        smoothnessSource = TerrainLayerSmoothnessSource.ConstantOnly });
                assigned.Add(id, layer);
            }
            foreach (string id in source.Surfaces)
                if (!assigned.ContainsKey(id))
                    throw new InvalidDataException("Missing terrain material binding for " + id);
            TerrainSurfaceAuthoring.GetPalette(source, Authoring);
        }

        private static Texture2D ConfigureTexture(string path, bool normal)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                throw new FileNotFoundException("Expected a staged terrain texture.", path);
            var textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != textureType || importer.sRGBTexture == normal ||
                !importer.mipmapEnabled || importer.wrapMode != TextureWrapMode.Repeat)
            {
                importer.textureType = textureType;
                importer.sRGBTexture = !normal;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
