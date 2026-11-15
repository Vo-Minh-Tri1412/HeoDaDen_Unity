using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MochiGrove.World.Editor
{
    public static class WorldPlayerBuild
    {
        internal const string BuildSessionKey = "MochiGrove.World.PlayerBuild";
        internal static int ExcludedInferenceKernels;

        public static void Build(string outputDirectory)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode before building.");
            var settings = WorldAssetFiles.Settings();
            GeneratedAssetLedger.RequireUnchanged(settings.ReceiptPath);
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new InvalidOperationException("Install Windows build support for this exact Editor before continuing.");
            Directory.CreateDirectory(outputDirectory);
            var catalog = AssetDatabase.LoadAssetAtPath<MochiGrove.World.Runtime.WorldCellCatalog>(settings.GeneratedDirectory + "/CellCatalog.asset");
            string[] scenes = catalog.Cells.Select(cell => TerrainCellBaker.ScenePath(settings, cell.Coordinate))
                .Append(WorldBootstrapBuilder.ScenePath(settings)).ToArray();
            foreach (string dependency in AssetDatabase.GetDependencies(scenes, true))
                if (dependency.EndsWith(".sentis", StringComparison.OrdinalIgnoreCase) || dependency.EndsWith(".onnx", StringComparison.OrdinalIgnoreCase) ||
                    AssetDatabase.GetMainAssetTypeAtPath(dependency)?.FullName == "Unity.InferenceEngine.ModelAsset")
                    throw new InvalidOperationException("This world-only build excludes unused inference kernels; a referenced AI model requires a reviewed build policy.");
            bool frameTiming = PlayerSettings.enableFrameTimingStats;
            try
            {
                ExcludedInferenceKernels = 0;
                SessionState.SetBool(BuildSessionKey, true);
                PlayerSettings.enableFrameTimingStats = true;
                ProjectConfigData.GenerateBuildLayout = true;
                AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult content);
                if (!string.IsNullOrEmpty(content.Error)) throw new InvalidOperationException("Addressables build failed: " + content.Error);
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { WorldBootstrapBuilder.ScenePath(settings) },
                    locationPathName = Path.Combine(outputDirectory, "WorldIsland.exe"),
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.Development
                };
                var report = BuildPipeline.BuildPlayer(options);
                File.WriteAllText(Path.Combine(outputDirectory, "build-summary.json"),
                    "{\"result\":\"" + report.summary.result + "\",\"totalBytes\":" + report.summary.totalSize +
                    ",\"errors\":" + report.summary.totalErrors + ",\"warnings\":" + report.summary.totalWarnings +
                    ",\"excludedUnusedInferenceKernels\":" + ExcludedInferenceKernels + "}");
                if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0)
                    throw new InvalidOperationException("Windows Player build did not finish without errors.");
            }
            finally { SessionState.SetBool(BuildSessionKey, false); PlayerSettings.enableFrameTimingStats = frameTiming; }
        }
    }
}
