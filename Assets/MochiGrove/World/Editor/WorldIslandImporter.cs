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
    public static class WorldIslandImporter
    {
        [MenuItem("MochiGrove/World Island/1. Validate source")]
        public static void ValidateSource() => WorldSourcePreparation.Load(WorldAssetFiles.Settings());

        [MenuItem("MochiGrove/World Island/2. Build 2x2 pilot")]
        public static void BuildPilot()
        {
            var settings = WorldAssetFiles.Settings();
            GeneratedAssetLedger.RequireUnchanged(settings.ReceiptPath);
            var source = WorldSourcePreparation.Load(settings);
            RequireMatchingRevision(settings, source);
            var definition = GetDefinition(settings, source);
            var palette = TerrainSurfaceAuthoring.GetPalette(source, settings.AuthoringDirectory);
            var entries = new List<WorldCellEntry>();
            for (int z = 3; z <= 4; z++)
                for (int x = 3; x <= 4; x++)
                    entries.Add(TerrainCellBaker.Bake(settings, source, definition, palette, new Vector2Int(x, z)));
            GeneratedAssetLedger.Save(settings.ReceiptPath, settings.GeneratedDirectory, source.Digest, "pilot-built-unvalidated");
            Debug.Log("[WorldIsland] Pilot saved. Native validation must pass before full generation.");
        }

        public static IslandDefinition GetDefinition(WorldImportSettings settings, SourceRasterSet source)
        {
            var definition = WorldAssetFiles.CreateOnce(settings.AuthoringDirectory + "/IslandDefinition.asset", () =>
            {
                var value = ScriptableObject.CreateInstance<IslandDefinition>();
                value.Configure("island-" + settings.Revision, source.CellsPerAxis, source.CellResolution,
                    source.Spacing, source.HeightBase, source.HeightRange);
                return value;
            });
            definition.Validate();
            if (definition.CellsPerAxis != source.CellsPerAxis || definition.CellResolution != source.CellResolution ||
                Math.Abs(definition.SampleSpacing - source.Spacing) > 1e-9 ||
                definition.HeightBase != source.HeightBase || definition.HeightRange != source.HeightRange)
                throw new InvalidDataException("Authored definition differs from the source. Create a new revision.");
            return definition;
        }

        public static void RequireMatchingRevision(WorldImportSettings settings, SourceRasterSet source)
        {
            if (File.Exists(settings.ReceiptPath) &&
                (string)JObject.Parse(File.ReadAllText(settings.ReceiptPath))["sourceDigest"] != source.Digest)
                throw new InvalidDataException("Source changed. Preserve this world and create a new revision/output folder.");
        }

        [MenuItem("MochiGrove/World Island/4. Build complete island")]
        public static void BuildAll()
        {
            var settings = WorldAssetFiles.Settings();
            GeneratedAssetLedger.RequireUnchanged(settings.ReceiptPath);
            var source = WorldSourcePreparation.Load(settings);
            RequireMatchingRevision(settings, source);
            if (File.Exists(WorldBootstrapBuilder.ScenePath(settings)))
            {
                var receipt = JObject.Parse(File.ReadAllText(settings.ReceiptPath));
                if ((string)receipt["phase"] != "complete" ||
                    !File.Exists(settings.GeneratedDirectory + "/WorldIsland_Windows.asset"))
                    throw new InvalidOperationException("Partial generation retained. Inspect its evidence before resuming.");
                AssetDatabase.LoadAssetAtPath<WorldCellCatalog>(settings.GeneratedDirectory + "/CellCatalog.asset").Validate();
                Debug.Log("[WorldIsland] Existing complete revision preserved; no source assets were rewritten.");
                return;
            }
            string reportPath = WorldPilotValidation.ReportPath(settings);
            if (!File.Exists(reportPath)) throw new InvalidOperationException("Validate the pilot before full generation.");
            var report = JObject.Parse(File.ReadAllText(reportPath));
            var palette = TerrainSurfaceAuthoring.GetPalette(source, settings.AuthoringDirectory);
            if (!(bool)report["passed"] || (string)report["sourceDigest"] != source.Digest ||
                (string)report["generatedReceiptSha256"] != GeneratedAssetLedger.Hash(settings.ReceiptPath) ||
                (string)report["paletteDependencyHash"] != AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(palette)).ToString())
                throw new InvalidOperationException("Pilot evidence no longer matches the current terrain or palette.");
            var definition = GetDefinition(settings, source);
            var entries = new List<WorldCellEntry>();
            try
            {
                for (int z = 0; z < definition.CellsPerAxis; z++)
                    for (int x = 0; x < definition.CellsPerAxis; x++)
                    {
                        var coordinate = new Vector2Int(x, z);
                        EditorUtility.DisplayProgressBar("World Island", TerrainCellBaker.CellName(coordinate), (z * definition.CellsPerAxis + x) / 64f);
                        entries.Add(TerrainCellBaker.Bake(settings, source, definition, palette, coordinate));
                        Scene scene = EditorSceneManager.OpenScene(TerrainCellBaker.ScenePath(settings, coordinate), OpenSceneMode.Additive);
                        try { TerrainProxyBaker.Bake(settings, WorldPilotValidation.GetCell(scene)); }
                        finally { EditorSceneManager.CloseScene(scene, true); }
                        Debug.Log("[WorldIsland] Baked cell/proxy " + coordinate);
                    }
                var catalog = WorldAssetFiles.CreateOnce(settings.GeneratedDirectory + "/CellCatalog.asset", () => ScriptableObject.CreateInstance<WorldCellCatalog>());
                catalog.Configure(definition, entries); catalog.Validate(); WorldAssetFiles.Save(catalog);
                WorldAddressables.Register(settings, catalog, palette);
                WorldBootstrapBuilder.Build(settings, definition, catalog);
                GeneratedAssetLedger.Save(settings.ReceiptPath, settings.GeneratedDirectory, source.Digest, "complete");
                Debug.Log("[WorldIsland] All 64 cells, proxies, Addressables and Windows profile saved.");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        [MenuItem("MochiGrove/World Island/Open island")]
        public static void OpenWorld()
        {
            string path = WorldBootstrapBuilder.ScenePath(WorldAssetFiles.Settings());
            if (!File.Exists(path)) throw new FileNotFoundException("Build the complete island first.", path);
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scene edits before switching to the island.");
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var view = SceneView.lastActiveSceneView;
            if (view != null)
            {
                view.rotation = Quaternion.Euler(55, -25, 0);
                view.Frame(new Bounds(new Vector3(0, 1000, 0), new Vector3(16254, 3200, 16254)), true);
            }
        }

        [MenuItem("MochiGrove/World Island/Select surface palette")]
        public static void SelectPalette() => Selection.activeObject = AssetDatabase.LoadAssetAtPath<TerrainSurfacePalette>(WorldAssetFiles.Settings().AuthoringDirectory + "/SurfacePalette.asset");
    }
}
