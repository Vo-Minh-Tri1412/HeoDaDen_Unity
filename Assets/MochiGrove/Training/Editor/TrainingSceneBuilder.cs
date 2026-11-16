using System;
using System.IO;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.View;
using MochiGrove.Training.Runtime;
using MochiGrove.World.Runtime;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
namespace MochiGrove.Training.Editor
{
    public static class TrainingSceneBuilder
    {
        private const string WorldScene = "Assets/MochiGrove/World/Generated/v004/WorldIsland.unity";
        [MenuItem("MochiGrove/Training/1. Build training content and scene")]
        public static void BuildAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode before authoring generation.");
            if (File.Exists(TrainingAssetFiles.ScenePath)) throw new InvalidOperationException("Training scene already exists. Preserve authoring; open it instead of rebuilding.");
            TrainingModelPreparation.ImportAndValidate();
            Scene previous = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(previous.path))
            {
                if (!Application.isBatchMode || previous.isDirty)
                    throw new InvalidOperationException("Save the current untitled scene before generating training content.");
                // A fresh batch Editor creates an unsaved default scene. Replace only that clean,
                // process-created scene; interactive/dirty scenes are never discarded.
                previous = EditorSceneManager.OpenScene(WorldScene, OpenSceneMode.Single);
            }
            Scene source = SceneManager.GetSceneByPath(WorldScene);
            bool closeSource = !source.isLoaded;
            if (closeSource) source = EditorSceneManager.OpenScene(WorldScene, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(source); // Do not create additively relative to the batch Editor's untitled scene.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var definition = TrainingContentBuilder.Build();
                var sourceRoot = source.GetRootGameObjects().Single(root => root.GetComponent<WorldBootstrap>() != null);
                var worldRoot = UnityEngine.Object.Instantiate(sourceRoot); worldRoot.name = "TrainingWorld";
                SceneManager.MoveGameObjectToScene(worldRoot, scene);
                worldRoot.SetActive(false);
                var bootstrap = worldRoot.GetComponent<WorldBootstrap>();
                UnityEngine.Object.DestroyImmediate(bootstrap.Explorer.gameObject);
                UnityEngine.Object.DestroyImmediate(bootstrap);
                var benchmark = worldRoot.GetComponent<WorldBenchmark>(); if (benchmark != null) UnityEngine.Object.DestroyImmediate(benchmark);
                var catalog = AssetDatabase.LoadAssetAtPath<WorldCellCatalog>("Assets/MochiGrove/World/Generated/v004/CellCatalog.asset");
                var island = catalog.Definition;
                var point = new Vector3(definition.SiteXZ.x, 0, definition.SiteXZ.y);
                if (!island.TryGetCell(point, out var cell)) throw new InvalidOperationException("Training site outside island.");
                string terrainPath = $"Assets/MochiGrove/World/Generated/v004/Terrain/Cell_{cell.x:D2}_{cell.y:D2}.asset";
                var terrain = AssetDatabase.LoadAssetAtPath<TerrainData>(terrainPath);
                if (terrain == null) throw new InvalidOperationException("Terrain data missing for training site.");
                Vector3 origin = island.CellOrigin(cell);
                float height = island.HeightBase + terrain.GetInterpolatedHeight((point.x - origin.x) / (float)island.CellSize,
                    (point.z - origin.z) / (float)island.CellSize);
                var hostRoot = TrainingAuthoring.Node("TrainingHost", null, Vector3.zero);
                var anchor = TrainingAuthoring.Node("RetainedReturnAnchor", hostRoot.transform, new Vector3(point.x, height + 1.45f, point.z)).transform;
                var contentRoot = TrainingAuthoring.Node("SessionContent", hostRoot.transform, Vector3.zero).transform;
                var world = worldRoot.GetComponent<WorldStreamer>();
                world.Configure(catalog, anchor, worldRoot.GetComponentInChildren<WorldDistantView>(true));
                var view = View(hostRoot.transform, anchor);
                var hud = TrainingUIBuilder.Build();
                var entry = hostRoot.AddComponent<TrainingEntry>();
                TrainingAuthoring.Reference(entry, "definition", definition); TrainingAuthoring.Reference(entry, "world", world);
                TrainingAuthoring.Reference(entry, "bindings", TrainingInputBuilder.Build()); TrainingAuthoring.Reference(entry, "view", view);
                TrainingAuthoring.Reference(entry, "hud", hud); TrainingAuthoring.Reference(entry, "returnAnchor", anchor);
                TrainingAuthoring.Reference(entry, "contentRoot", contentRoot);
                RenderSettings.sun = worldRoot.GetComponentsInChildren<Light>(true).Single(light => light.type == LightType.Directional);
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.48f, 0.58f, 0.68f);
                RenderSettings.ambientEquatorColor = new Color(0.28f, 0.32f, 0.34f);
                RenderSettings.ambientGroundColor = new Color(0.16f, 0.18f, 0.16f);
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.000035f;
                RenderSettings.fogColor = new Color(0.53f, 0.66f, 0.75f);
                RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>("Assets/MochiGrove/World/Authoring/v004/Sky.mat");
                worldRoot.SetActive(true);
                TrainingAssetFiles.EnsureFolder(Path.GetDirectoryName(TrainingAssetFiles.ScenePath));
                if (!EditorSceneManager.SaveScene(scene, TrainingAssetFiles.ScenePath)) throw new IOException("Training scene save failed.");
                TrainingAssetFiles.WriteEvidence("site-authoring.json", $"{{\"x\":{point.x},\"z\":{point.z},\"height\":{height.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"cellX\":{cell.x},\"cellZ\":{cell.y}}}");
                Profile(); AssetDatabase.SaveAssets();
                Debug.Log("[TrainingBuilder] Authored assets/scene/profile created. Runtime validation still required.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                if (closeSource) EditorSceneManager.CloseScene(source, true);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
        }

        private static ThirdPersonView View(Transform host, Transform anchor)
        {
            var pivot = TrainingAuthoring.Node("CameraPivot", host, anchor.position).transform;
            var cameraObject = TrainingAuthoring.Node("Main Camera", host, anchor.position - Vector3.forward * 4);
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>(); camera.nearClipPlane = 0.1f; camera.farClipPlane = 24000; camera.fieldOfView = 65;
            cameraObject.AddComponent<AudioListener>();
            var brain = cameraObject.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.15f);
            var free = Rig(host, pivot, "FreeCamera", 65, 4);
            var aim = Rig(host, pivot, "AimCamera", 50, 2.5f); aim.enabled = false;
            var view = host.gameObject.AddComponent<ThirdPersonView>();
            TrainingAuthoring.Reference(view, "view", camera); TrainingAuthoring.Reference(view, "brain", brain);
            TrainingAuthoring.Reference(view, "freeCamera", free); TrainingAuthoring.Reference(view, "aimCamera", aim);
            TrainingAuthoring.Reference(view, "pivot", pivot); return view;
        }

        private static CinemachineCamera Rig(Transform host, Transform pivot, string name, float fov, float distance)
        {
            var node = TrainingAuthoring.Node(name, host, Vector3.zero);
            var camera = node.AddComponent<CinemachineCamera>(); camera.Follow = pivot; camera.Lens.FieldOfView = fov;
            var follow = node.AddComponent<CinemachineThirdPersonFollow>();
            follow.CameraDistance = distance; follow.ShoulderOffset = new Vector3(0.3f, 0.2f, 0); follow.VerticalArmLength = 0.3f;
            follow.CameraSide = 1; follow.Damping = Vector3.one * 0.1f;
            follow.AvoidObstacles.Enabled = true; follow.AvoidObstacles.CollisionFilter = ~0;
            follow.AvoidObstacles.IgnoreTag = "Player"; follow.AvoidObstacles.CameraRadius = 0.2f;
            follow.AvoidObstacles.DampingIntoCollision = 0; follow.AvoidObstacles.DampingFromCollision = 0.1f;
            return camera;
        }

        private static void Profile()
        {
            string path = TrainingAssetFiles.Authoring + "/MeadowTraining_Windows.asset";
            if (File.Exists(path)) return;
            var windows = BuildProfile.GetInstalledPlatformModules().Single(module => module.displayName == "Windows");
            var profile = BuildProfile.CreateBuildProfile(new UnityEngine.GUID(windows.platformGuid.ToString()), "MeadowTraining_Windows", null);
            profile.overrideGlobalScenes = true; profile.scenes = new[] { new EditorBuildSettingsScene(TrainingAssetFiles.ScenePath, true) };
            EditorUtility.SetDirty(profile); AssetDatabase.SaveAssets();
            string error = AssetDatabase.MoveAsset(AssetDatabase.GetAssetPath(profile), path);
            if (!string.IsNullOrEmpty(error)) throw new IOException(error);
        }

        [MenuItem("MochiGrove/Training/Open training scene")]
        public static void Open() => EditorSceneManager.OpenScene(TrainingAssetFiles.ScenePath);
    }
}
