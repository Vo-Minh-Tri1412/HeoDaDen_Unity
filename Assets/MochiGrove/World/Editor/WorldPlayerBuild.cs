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
            => BuildScene(outputDirectory, WorldBootstrapBuilder.ScenePath(WorldAssetFiles.Settings()), "WorldIsland.exe");

        // Alternate authored hosts share world Addressables and the same reviewed compute-stripping policy.
        public static void BuildScene(string outputDirectory, string bootstrapScene, string executableName)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode before building.");
            if (string.IsNullOrWhiteSpace(bootstrapScene) || !File.Exists(bootstrapScene) ||
                Path.GetFileName(executableName) != executableName || !executableName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("A saved bootstrap scene and executable filename are required.");
            var settings = WorldAssetFiles.Settings();
            GeneratedAssetLedger.RequireUnchanged(settings.ReceiptPath);
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new InvalidOperationException("Install Windows build support for this exact Editor before continuing.");
            Directory.CreateDirectory(outputDirectory);
            var catalog = AssetDatabase.LoadAssetAtPath<MochiGrove.World.Runtime.WorldCellCatalog>(settings.GeneratedDirectory + "/CellCatalog.asset");
            string[] scenes = catalog.Cells.Select(cell => TerrainCellBaker.ScenePath(settings, cell.Coordinate))
                .Append(bootstrapScene).ToArray();
            foreach (string dependency in AssetDatabase.GetDependencies(scenes, true))
                if (dependency.EndsWith(".sentis", StringComparison.OrdinalIgnoreCase) || dependency.EndsWith(".onnx", StringComparison.OrdinalIgnoreCase) ||
                    AssetDatabase.GetMainAssetTypeAtPath(dependency)?.FullName == "Unity.InferenceEngine.ModelAsset")
                    throw new InvalidOperationException("This world-only build excludes unused inference kernels; a referenced AI model requires a reviewed build policy.");
            bool release = string.Equals(System.Environment.GetEnvironmentVariable("MOCHI_BUILD_RELEASE"), "1",
                StringComparison.Ordinal);
            bool frameTiming = PlayerSettings.enableFrameTimingStats;
            try
            {
                ExcludedInferenceKernels = 0;
                SessionState.SetBool(BuildSessionKey, true);
                PlayerSettings.enableFrameTimingStats = !release;
                ProjectConfigData.GenerateBuildLayout = !release;
                AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult content);
                if (!string.IsNullOrEmpty(content.Error)) throw new InvalidOperationException("Addressables build failed: " + content.Error);
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { bootstrapScene },
                    locationPathName = Path.Combine(outputDirectory, executableName),
                    target = BuildTarget.StandaloneWindows64,
                    options = release ? BuildOptions.None : BuildOptions.Development
                };
                var report = BuildPipeline.BuildPlayer(options);
                File.WriteAllText(Path.Combine(outputDirectory, "build-summary.json"),
                    "{\"result\":\"" + report.summary.result + "\",\"totalBytes\":" + report.summary.totalSize +
                    ",\"errors\":" + report.summary.totalErrors + ",\"warnings\":" + report.summary.totalWarnings +
                    ",\"release\":" + (release ? "true" : "false") +
                    ",\"excludedUnusedInferenceKernels\":" + ExcludedInferenceKernels + "}");
                if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0)
                    throw new InvalidOperationException("Windows Player build did not finish without errors.");
            }
            finally { SessionState.SetBool(BuildSessionKey, false); PlayerSettings.enableFrameTimingStats = frameTiming; }
        }
    }
}
