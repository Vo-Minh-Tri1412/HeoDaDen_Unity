using System;
using System.Linq;
using MochiGrove.TitanMission.Integration;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;

namespace MochiGrove.TitanMission.Editor
{
    [InitializeOnLoad]
    internal static class TitanFeatureLabMenu
    {
        static TitanFeatureLabMenu() => BuildPlayerWindow.RegisterBuildPlayerHandler(BuildPlayer);

        [MenuItem("MochiGrove/Labs/L1 Melee", false, 1)] private static void Melee() => Open(0);
        [MenuItem("MochiGrove/Labs/L2 NPC Reactions", false, 2)] private static void Reactions() => Open(1);
        [MenuItem("MochiGrove/Labs/L3 Fire and Heat", false, 3)] private static void Heat() => Open(2);
        [MenuItem("MochiGrove/Labs/L4 Tabby", false, 4)] private static void Tabby() => Open(3);
        [MenuItem("MochiGrove/Labs/L5 Stealth", false, 5)] private static void Stealth() => Open(4);
        [MenuItem("MochiGrove/Labs/L6 Magic", false, 6)] private static void Magic() => Open(5);
        [MenuItem("MochiGrove/Labs/L7 Environment Rules", false, 7)] private static void Environment() => Open(6);

        private static void Open(int index)
        {
            string path = FeatureLabScenes.Path(index);
            if (EditorApplication.isPlaying) FeatureLab.Load(path);
            else if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(path);
        }

        private static void BuildPlayer(BuildPlayerOptions options)
        {
            options = IncludeLabScenes(options);
            BuildPlayerWindow.DefaultBuildMethods.BuildPlayer(options);
        }

        // Build options are ephemeral. The active Build Profile retains its two normal game scenes.
        internal static BuildPlayerOptions IncludeLabScenes(BuildPlayerOptions options)
        {
            if ((options.options & BuildOptions.Development) == 0 ||
                !options.scenes.Any(path => path == "Assets/MochiGrove/Shell/Scenes/Boot.unity")) return options;
            var paths = Enumerable.Range(0, FeatureLabScenes.Names.Length).Select(FeatureLabScenes.Path).ToArray();
            foreach (var path in paths)
                if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(path))
                    throw new BuildFailedException("Missing Feature Lab scene " + path);
            options.scenes = options.scenes.Concat(paths).Distinct(StringComparer.Ordinal).ToArray();
            return options;
        }
    }
}

