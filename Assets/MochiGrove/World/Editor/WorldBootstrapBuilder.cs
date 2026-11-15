using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MochiGrove.World.Editor
{
    public static class WorldBootstrapBuilder
    {
        public static string ScenePath(WorldImportSettings settings) => settings.GeneratedDirectory + "/WorldIsland.unity";

        public static void Build(WorldImportSettings settings, IslandDefinition definition, WorldCellCatalog catalog)
        {
            string path = ScenePath(settings);
            if (File.Exists(path)) throw new InvalidOperationException("Bootstrap already exists; preserve authored scene content.");
            Scene previous = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var world = new GameObject("WorldIsland");
                var distant = new GameObject("DistantTerrain").AddComponent<WorldDistantView>();
                distant.transform.SetParent(world.transform, false);
                var proxies = new List<WorldProxyEntry>();
                foreach (var cell in catalog.Cells)
                {
                    var proxy = new GameObject(TerrainCellBaker.CellName(cell.Coordinate));
                    proxy.transform.SetParent(distant.transform, false);
                    proxy.transform.position = definition.CellOrigin(cell.Coordinate);
                    proxy.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(TerrainProxyBaker.AssetPath(settings, cell.Coordinate, "_Mesh.asset"));
                    var renderer = proxy.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(TerrainProxyBaker.AssetPath(settings, cell.Coordinate, ".mat"));
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    if (renderer.sharedMaterial == null || proxy.GetComponent<MeshFilter>().sharedMesh == null)
                        throw new InvalidDataException("Distant proxy is incomplete: " + cell.Id);
                    proxies.Add(new WorldProxyEntry(cell.Coordinate, renderer));
                }
                distant.Configure(proxies);
                var rig = new GameObject("ExplorerCapsule"); rig.transform.SetParent(world.transform, false);
                rig.transform.position = new Vector3(definition.SpawnXZ.x, definition.HeightBase + definition.HeightRange + 10, definition.SpawnXZ.y);
                var controller = rig.AddComponent<CharacterController>();
                controller.height = 2; controller.radius = 0.35f; controller.center = Vector3.zero;
                controller.slopeLimit = 45; controller.stepOffset = 0.35f; controller.minMoveDistance = 0;
                controller.enabled = false;
                var cameraObject = new GameObject("Main Camera"); cameraObject.tag = "MainCamera";
                cameraObject.transform.SetParent(rig.transform, false); cameraObject.transform.localPosition = Vector3.up * 0.7f;
                var camera = cameraObject.AddComponent<Camera>(); camera.nearClipPlane = 0.1f; camera.farClipPlane = 24000; camera.fieldOfView = 65;
                cameraObject.AddComponent<AudioListener>();
                var streamer = world.AddComponent<WorldStreamer>(); streamer.Configure(catalog, rig.transform, distant);
                var explorer = rig.AddComponent<WorldExplorer>(); explorer.Configure(streamer, cameraObject.transform, controller);
                var bootstrap = world.AddComponent<WorldBootstrap>(); bootstrap.Configure(streamer, explorer);
                world.AddComponent<WorldBenchmark>().Configure(bootstrap);
                var sunObject = new GameObject("Sun"); sunObject.transform.SetParent(world.transform, false);
                var sun = sunObject.AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.3f;
                sun.color = new Color(1, 0.96f, 0.87f); sun.shadows = LightShadows.Soft;
                sunObject.transform.rotation = Quaternion.Euler(42, -32, 0);
                RenderSettings.sun = sun;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.48f, 0.58f, 0.68f);
                RenderSettings.ambientEquatorColor = new Color(0.28f, 0.32f, 0.34f);
                RenderSettings.ambientGroundColor = new Color(0.16f, 0.18f, 0.16f);
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogDensity = 0.000035f; RenderSettings.fogColor = new Color(0.53f, 0.66f, 0.75f);
                RenderSettings.skybox = WorldAssetFiles.CreateOnce(settings.AuthoringDirectory + "/Sky.mat", () =>
                    new Material(Shader.Find("Skybox/Procedural")) { name = "IslandSky" });
                // Sea-level reference only; no river, swimming or water simulation is represented.
                var sea = GameObject.CreatePrimitive(PrimitiveType.Plane); sea.name = "SeaLevelReference";
                sea.transform.SetParent(world.transform, false); sea.transform.localScale = Vector3.one * ((float)definition.WorldSize * 1.5f / 10);
                UnityEngine.Object.DestroyImmediate(sea.GetComponent<Collider>());
                sea.GetComponent<MeshRenderer>().sharedMaterial = WorldAssetFiles.CreateOnce(settings.AuthoringDirectory + "/SeaLevelReference.mat", () =>
                {
                    var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    material.SetColor("_BaseColor", new Color(0.035f, 0.19f, 0.27f)); material.SetFloat("_Smoothness", 0.45f);
                    return material;
                });
                WorldAssetFiles.EnsureFolder(Path.GetDirectoryName(path));
                if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException("Could not save island bootstrap.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
            string profilePath = settings.GeneratedDirectory + "/WorldIsland_Windows.asset";
            if (!File.Exists(profilePath))
            {
                var windows = BuildProfile.GetInstalledPlatformModules().Single(module => module.displayName == "Windows");
                var profile = BuildProfile.CreateBuildProfile(new UnityEngine.GUID(windows.platformGuid.ToString()), "WorldIsland_" + settings.Revision + "_Windows", null);
                profile.overrideGlobalScenes = true;
                profile.scenes = new[] { new EditorBuildSettingsScene(path, true) };
                WorldAssetFiles.Save(profile);
                string error = AssetDatabase.MoveAsset(AssetDatabase.GetAssetPath(profile), profilePath);
                if (!string.IsNullOrEmpty(error)) throw new IOException(error);
            }
        }
    }
}
