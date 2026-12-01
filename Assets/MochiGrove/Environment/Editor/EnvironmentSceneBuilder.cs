using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using MochiGrove.Environment.Integration;
using MochiGrove.Training.Runtime;
using MochiGrove.World.Editor;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MochiGrove.Environment.Editor
{
    public static class EnvironmentSceneBuilder
    {
        private const string Original = "Assets/MochiGrove/Training/Scenes/MeadowTraining.unity";
        [MenuItem("MochiGrove/Environment/1. Create calibration scene")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) throw new InvalidOperationException("Exit Play Mode/compilation before authoring.");
            if (File.Exists(EnvironmentAssetFiles.Scene)) throw new InvalidOperationException("Preserve the existing authored Environment scene; open it instead of overwriting.");
            if (SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save current scene before creating calibration content.");
            string evidence = EnvironmentAssetFiles.Evidence(); string originalHash = Hash(Original);
            EnvironmentCalibrationAssets.BuildMaterials(); var definition = EnvironmentCalibrationAssets.Definition();
            EnvironmentAssetFiles.Folder(Path.GetDirectoryName(EnvironmentAssetFiles.Scene));
            var scene = EditorSceneManager.OpenScene(Original, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(scene, EnvironmentAssetFiles.Scene, true)) throw new IOException("Native scene copy failed.");
            scene = EditorSceneManager.OpenScene(EnvironmentAssetFiles.Scene, OpenSceneMode.Single);
            // Scene transitions may unload assets held only by a local managed reference.
            definition = AssetDatabase.LoadAssetAtPath<TrainingDefinition>(EnvironmentAssetFiles.Authoring + "/EnvironmentTraining.asset");
            if (definition == null) throw new InvalidOperationException("Authored environment definition could not be reloaded.");
            var entry = scene.GetRootGameObjects().Select(root => root.GetComponent<TrainingEntry>()).Single(item => item != null);
            EnvironmentAssetFiles.Reference(entry, "definition", definition);
            var host = entry.gameObject.AddComponent<EnvironmentWorldHost>(); EnvironmentCalibrationAssets.ConfigureHost(host);
            EnvironmentAssetFiles.Reference(entry, "environment", host);
            var fixtures = EnvironmentFixtureBuilder.Build(host, definition.SiteXZ);
            EnvironmentAssetFiles.Reference(host, "sceneContent", fixtures.Root);
            EnvironmentAssetFiles.Edit(host, s =>
            {
                var emitters = s.FindProperty("emitters"); emitters.arraySize = 2; emitters.GetArrayElementAtIndex(0).objectReferenceValue = fixtures.Heat; emitters.GetArrayElementAtIndex(1).objectReferenceValue = fixtures.Cold;
                var policies = s.FindProperty("damagePolicies"); policies.arraySize = 1; policies.GetArrayElementAtIndex(0).objectReferenceValue = fixtures.Damage;
            });
            EnvironmentUIBuilder.Build(entry, host, fixtures.Water, fixtures.Heat, fixtures.Cold);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Environment scene save failed.");
            BuildProfile(); AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            if (Hash(Original) != originalHash) throw new InvalidOperationException("Original training scene changed unexpectedly; evidence preserved.");
            File.WriteAllText(Path.Combine(evidence, "authoring.json"), "{\"scene\":\"" + EnvironmentAssetFiles.Scene + "\",\"originalSceneSha256\":\"" + originalHash + "\",\"originalPreserved\":true,\"calibrationOnly\":true}");
            Debug.Log("[Environment] Authored calibration scene with native Unity assets; original training scene preserved.");
        }
        [MenuItem("MochiGrove/Environment/Open calibration scene")]
        public static void Open() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(EnvironmentAssetFiles.Scene); }
        public static void ClassifyExistingIndicators()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != EnvironmentAssetFiles.Scene || EditorApplication.isPlaying) throw new InvalidOperationException("Open the owned calibration scene in Edit Mode.");
            foreach (var root in scene.GetRootGameObjects()) foreach (var emitter in root.GetComponentsInChildren<EnvironmentThermalEmitter>(true))
            {
                var marker = emitter.GetComponent<EnvironmentExclusion>(); if (marker == null) marker = emitter.gameObject.AddComponent<EnvironmentExclusion>();
                EnvironmentAssetFiles.Edit(marker, s => s.FindProperty("reason").stringValue = "Debug source indicator only; not a material body.");
            }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }
        public static void BindOwnedSceneDefinition()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != EnvironmentAssetFiles.Scene || EditorApplication.isPlaying) throw new InvalidOperationException("Open the owned calibration scene in Edit Mode.");
            var definition = AssetDatabase.LoadAssetAtPath<TrainingDefinition>(EnvironmentAssetFiles.Authoring + "/EnvironmentTraining.asset");
            if (definition == null) throw new InvalidOperationException("Authored definition missing; preserve existing assets for inspection.");
            definition.Validate();
            var entry = scene.GetRootGameObjects().Select(root => root.GetComponent<TrainingEntry>()).Single(item => item != null);
            EnvironmentAssetFiles.Reference(entry, "definition", definition); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }
        public static void BuildWindows()
        {
            string output = System.Environment.GetEnvironmentVariable("MOCHI_ENV_PLAYER_OUTPUT");
            if (string.IsNullOrEmpty(output) || !Path.IsPathRooted(output)) throw new InvalidOperationException("External MOCHI_ENV_PLAYER_OUTPUT required.");
            WorldPlayerBuild.BuildScene(output, EnvironmentAssetFiles.Scene, "EnvironmentValidation.exe");
        }
        private static void BuildProfile()
        {
            string path = EnvironmentAssetFiles.Authoring + "/EnvironmentValidation_Windows.asset"; if (File.Exists(path)) return;
            var windows = UnityEditor.Build.Profile.BuildProfile.GetInstalledPlatformModules().Single(module => module.displayName == "Windows");
            var value = UnityEditor.Build.Profile.BuildProfile.CreateBuildProfile(new UnityEngine.GUID(windows.platformGuid.ToString()), "EnvironmentValidation_Windows", null);
            value.overrideGlobalScenes = true; value.scenes = new[] { new EditorBuildSettingsScene(EnvironmentAssetFiles.Scene, true) };
            EditorUtility.SetDirty(value); AssetDatabase.SaveAssets(); string error = AssetDatabase.MoveAsset(AssetDatabase.GetAssetPath(value), path);
            if (!string.IsNullOrEmpty(error)) throw new IOException(error);
        }
        private static string Hash(string path) { using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant(); }
    }
}
