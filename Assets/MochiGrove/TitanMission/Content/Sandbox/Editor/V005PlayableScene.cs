using System;
using System.IO;
using System.Linq;
using MochiGrove.TitanMission.Integration;
using MochiGrove.TitanMission.Runtime;
using MochiGrove.World.Editor;
using MochiGrove.World.Editor.Ecosystem;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    public static class V005PlayableScene
    {
        private const string Output = EcosystemPlayableArea.Output;
        private const string LayoutPath = "Assets/MochiGrove/TitanMission/Content/Sandbox/V005 Mission Layout.asset";
        private const string SourceBoot = "Assets/MochiGrove/Shell/Scenes/Boot.unity";
        private const string SourceSandbox = "Assets/MochiGrove/TitanMission/Content/Sandbox/TheBlueSandbox.unity";
        private const string BootPath = Output + "/BootV005.unity";
        private const string SandboxPath = Output + "/TheBlueSandboxV005.unity";
        private const string ProfilePath = Output + "/TheBlueV005-Windows.asset";

        [MenuItem("MochiGrove/World Island/Ecosystem/Bake playable v005 area")]
        public static void BakeFromMenu()
        {
            if (EditorUtility.DisplayDialog("Bake playable v005", "Build the 1.28 km forest edge area and its Windows profile?", "Bake", "Cancel") &&
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Author(reset: false);
        }

        public static void BakeFromCommandLine()
        {
            int result = 0;
            try { Author(System.Environment.GetEnvironmentVariable("MOCHI_ECOSYSTEM_RESET") == "1"); }
            catch (Exception error) { Debug.LogException(error); result = 1; }
            EditorApplication.Exit(result);
        }

        private static void Author(bool reset)
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            int mipmapLimit = QualitySettings.globalTextureMipmapLimit;
            try
            {
                Scene staging = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
                QualitySettings.globalTextureMipmapLimit = Mathf.Max(mipmapLimit, 2);
                EditorUtility.UnloadUnusedAssetsImmediate(true);
                var (definition, cell) = EcosystemPlayableArea.Bake(reset);
                var terrain = cell.Terrain;
                var ground = cell.gameObject;
                EditorUtility.UnloadUnusedAssetsImmediate(true);

                Scene scene = EditorSceneManager.OpenScene(SourceSandbox, OpenSceneMode.Additive);
                SceneManager.MoveGameObjectToScene(ground, scene);
                SceneManager.SetActiveScene(scene);
                EditorSceneManager.CloseScene(staging, true);
                var host = scene.GetRootGameObjects().Select(node => node.GetComponent<TitanMissionHost>()).Single(value => value);
                var hostData = new SerializedObject(host);
                var field = (TitanV004Field)hostData.FindProperty("field").objectReferenceValue;
                var fieldData = new SerializedObject(field);
                var world = (WorldStreamer)fieldData.FindProperty("world").objectReferenceValue;
                var focus = (Transform)fieldData.FindProperty("bootFocus").objectReferenceValue;
                var spawn = (Transform)hostData.FindProperty("fieldSpawn").objectReferenceValue;

                var original = (MissionTuning)hostData.FindProperty("tuning").objectReferenceValue;
                var layoutSource = AssetDatabase.LoadAssetAtPath<MissionLayout>(LayoutPath)
                    ?? throw new FileNotFoundException(LayoutPath);
                var layout = Copy(layoutSource, "V005GroundedLayout.asset");
                var layoutData = new SerializedObject(layout);

                Vector3 Ground(Vector3 point) =>
                    new Vector3(point.x, terrain.SampleHeight(point) + terrain.transform.position.y, point.z);
                void GroundProperty(SerializedProperty value) => value.vector3Value = Ground(value.vector3Value);

                GroundProperty(layoutData.FindProperty("nest"));
                GroundProperty(layoutData.FindProperty("eggStart"));
                foreach (SerializedProperty camp in layoutData.FindProperty("camps"))
                    GroundProperty(camp.FindPropertyRelative("position"));
                foreach (SerializedProperty route in layoutData.FindProperty("witnessRoutes"))
                {
                    GroundProperty(route.FindPropertyRelative("post"));
                    GroundProperty(route.FindPropertyRelative("home"));
                    if (route.FindPropertyRelative("useReturnWaypoint").boolValue)
                        GroundProperty(route.FindPropertyRelative("returnWaypoint"));
                }
                layoutData.ApplyModifiedPropertiesWithoutUndo();
                WorldAssetFiles.Save(layout);

                var tuning = Copy(original, "V005Tuning.asset");
                var expedition = Copy(original.expedition, "V005Expedition.asset");
                var oldSpawn = spawn.position;
                Vector3 MoveSite(Vector3 point) => Ground(layout.OpeningCamp + (point - oldSpawn));
                var expeditionData = new SerializedObject(expedition);
                var mount = expeditionData.FindProperty("mountOrigin");
                mount.vector3Value = MoveSite(mount.vector3Value);
                foreach (SerializedProperty animal in expeditionData.FindProperty("wildlife"))
                {
                    var origin = animal.FindPropertyRelative("origin");
                    origin.vector3Value = MoveSite(origin.vector3Value);
                }
                expeditionData.ApplyModifiedPropertiesWithoutUndo();
                WorldAssetFiles.Save(expedition);
                tuning.expedition = expedition;
                var tuningData = new SerializedObject(tuning);
                tuningData.FindProperty("layout").objectReferenceValue = layout;
                tuningData.ApplyModifiedPropertiesWithoutUndo();
                WorldAssetFiles.Save(tuning);
                _ = new MissionSession(tuning, layout.Nest, layout.OpeningCamp);

                hostData.FindProperty("tuning").objectReferenceValue = tuning;
                hostData.ApplyModifiedPropertiesWithoutUndo();
                var titan = (Component)hostData.FindProperty("titan").objectReferenceValue;
                titan.transform.position = MoveSite(titan.transform.position);
                spawn.position = focus.position = layout.OpeningCamp;
                // TODO(author) Opening look direction follows the walk from meadow to the forest edge.
                ((Transform)fieldData.FindProperty("plainExit").objectReferenceValue).position =
                    Ground(new Vector3(490f, 0f, layout.OpeningCamp.z));
                fieldData.FindProperty("snowExposure").floatValue = 12f;
                fieldData.FindProperty("plainExposure").floatValue = 12f;
                fieldData.FindProperty("landscapes").ClearArray();
                fieldData.FindProperty("iceDeck").objectReferenceValue = null;
                fieldData.FindProperty("channel").objectReferenceValue = null;
                fieldData.ApplyModifiedPropertiesWithoutUndo();

                var sandbox = new SerializedObject(hostData.FindProperty("sandbox").objectReferenceValue);
                foreach (string fieldName in new[] { "iceTilePrefab", "riverSupply", "riverChillSpell", "meadowGrass", "groundScatter" })
                    sandbox.FindProperty(fieldName).objectReferenceValue = null;
                sandbox.ApplyModifiedPropertiesWithoutUndo();

                // The copied corridor's props and water belong to another set of coordinates.
                // Remove their generated objects from this scene copy so they cannot occlude or collide with the crop.
                foreach (string name in new[]
                {
                    "Ice bridge (field)", "Local channel water", "Cầu băng", "River", "River boundary",
                    "Snow route", "Central Plains", "Side ford for Tuxedo", "Outer wall west", "Outer wall east",
                    "Ridge boulder", "Reactive placements (generated)"
                })
                {
                    var node = host.transform.Find(name);
                    if (node) Object.DestroyImmediate(node.gameObject);
                }
                foreach (Transform node in world.transform.Cast<Transform>().ToArray())
                    if (node != focus) Object.DestroyImmediate(node.gameObject);
                foreach (var behaviour in world.GetComponents<MonoBehaviour>())
                    if (behaviour != world) Object.DestroyImmediate(behaviour);
                world.name = "Island v005 terrain";
                world.ConfigureResident(definition, cell, focus);

                SaveCopy(scene, SandboxPath);
                Scene boot = EditorSceneManager.OpenScene(SourceBoot);
                var shell = boot.GetRootGameObjects().Select(node => node.GetComponent("GameShellController")).Single(value => value);
                var shellData = new SerializedObject(shell);
                shellData.FindProperty("gameplayScene").stringValue = SandboxPath;
                shellData.ApplyModifiedPropertiesWithoutUndo();
                SaveCopy(boot, BootPath);
                ConfigureProfile();
                AssetDatabase.SaveAssets();
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
                EditorUtility.UnloadUnusedAssetsImmediate(true);
                QualitySettings.globalTextureMipmapLimit = mipmapLimit;
                if (setup.Any(scene => scene.isLoaded && !string.IsNullOrEmpty(scene.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        private static T Copy<T>(T source, string fileName) where T : ScriptableObject
        {
            var copy = WorldAssetFiles.CreateOnce(Output + "/" + fileName, () => Object.Instantiate(source));
            EditorUtility.CopySerialized(source, copy);
            return copy;
        }

        private static void SaveCopy(Scene scene, string destination)
        {
            if (!EditorSceneManager.SaveScene(scene, destination, saveAsCopy: true))
                throw new IOException("Could not save generated scene: " + destination);
        }

        private static void ConfigureProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(ProfilePath);
            if (!profile)
            {
                var windows = BuildProfile.GetInstalledPlatformModules().Single(module => module.displayName == "Windows");
                profile = BuildProfile.CreateBuildProfile(new GUID(windows.platformGuid.ToString()), "TheBlueV005-Windows", null);
                string error = AssetDatabase.MoveAsset(AssetDatabase.GetAssetPath(profile), ProfilePath);
                if (error.Length != 0) throw new IOException(error);
            }
            profile.overrideGlobalScenes = true;
            profile.scenes = new[] { new EditorBuildSettingsScene(BootPath, true), new EditorBuildSettingsScene(SandboxPath, true) };
            WorldAssetFiles.Save(profile);
        }
    }
}
