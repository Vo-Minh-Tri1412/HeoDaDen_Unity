using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.TitanMission.Integration;
using MochiGrove.TitanMission.Runtime;
using MochiGrove.World.Editor;
using MochiGrove.World.Runtime;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Splines;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        private const string ForestRoot = Content + "/ForestPilot";
        private const string ForestScene = ForestRoot + "/TheBlueForestPilot.unity";
        private const string ForestArt = ForestRoot + "/Baked";
        private const string MegaKit = "Assets/ThirdParty/Quaternius/StylizedNatureMegaKitStandard/";
        private const string Blox = "Assets/ThirdParty/BloxBits/ForestFree/";
        private const string Cliff = "Assets/ThirdParty/SimplePolygon/LayeredCliffs/";
        private const string StarterNature = "Assets/ThirdParty/InnerverseInteractive/UltimateNatureStarter/";
        private const string Textures = "Assets/MochiGrove/PlayerEnvironment/Authoring/Textures/";
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        [MenuItem("MochiGrove/The Blue/Open Forest Pilot")]
        public static void OpenForestPilot()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ForestScene);
        }

        public static void BuildForestPilotWindows()
        {
            string output = System.Environment.GetEnvironmentVariable("MOCHI_FOREST_PLAYER_OUTPUT");
            if (string.IsNullOrWhiteSpace(output) || !Path.IsPathRooted(output))
                throw new InvalidOperationException("Set MOCHI_FOREST_PLAYER_OUTPUT.");
            WorldPlayerBuild.BuildScene(output, ForestScene, "HeoDaDenForestPilot.exe");
            var credits = new[]
            {
                MegaKit + "CREDITS.md", Blox + "CREDITS.md", Cliff + "CREDITS.md", StarterNature + "CREDITS.md"
            };
            File.WriteAllText(Path.Combine(output, "Environment-Credits.md"), string.Join("\n", credits.Select(File.ReadAllText)));
        }

        [MenuItem("MochiGrove/The Blue/Bake Forest Pilot")]
        public static void BakeForestPilot()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode to bake the pilot.");
            if (!AssetDatabase.IsValidFolder(ForestArt)) AssetDatabase.CreateFolder(ForestRoot, "Baked");
            if (!File.Exists(ForestScene) && !AssetDatabase.CopyAsset(SandboxScene, ForestScene))
                throw new IOException("Cannot copy the verified Sandbox scene.");
            var scene = EditorSceneManager.OpenScene(ForestScene, OpenSceneMode.Single);
            var host = scene.GetRootGameObjects().Select(node => node.GetComponent<TitanMissionHost>()).Single(node => node);
            var world = scene.GetRootGameObjects().Select(node => node.GetComponent<WorldStreamer>()).Single(node => node);
            var water = host.transform.Find("Local channel water");
            var canonical = SourceForestCatalog();
            var source = new ForestPilotTerrain(canonical.Definition, water);
            var oldProof = host.GetComponent<TitanSandboxProof>();
            if (oldProof) Object.DestroyImmediate(oldProof);

            var routes = BuildForestSplines(source);
            Vector2[][] path = ForestPilotTerrain.Sample(routes);
            var settings = new SerializedObject(host);
            var tuning = (MissionTuning)settings.FindProperty("tuning").objectReferenceValue;
            var spawn = (Transform)settings.FindProperty("fieldSpawn").objectReferenceValue;
            var titan = (TitanLure)settings.FindProperty("titan").objectReferenceValue;
            var anchors = tuning.witnesses.SelectMany(witness => new[]
            {
                Xz(witness.post), Xz(witness.home), Xz(witness.returnWaypoint)
            }).Concat(new[] { Xz(spawn.position), Xz(titan.transform.position), Xz(tuning.sandboxNest),
                new Vector2(2096.263f,4823.477f), new Vector2(2088.485f,4794.485f), new Vector2(2071.515f,4777.515f),
                new Vector2(2027,4780), new Vector2(2017,4784), new Vector2(2023,4784), new Vector2(2010.75f,4784),
                new Vector2(2067.8f,4753.8f), new Vector2(2070.1f,4760) }).ToArray();
            var field = BakeHeightVariants(canonical.Definition, water, path, anchors);
            PaintForestLand(source, field, path, canonical.Definition);
            var dryWidth = new Vector2[] { new Vector2(.9f, 1.05f), new Vector2(1.33f, 1.12f), new Vector2(.7f, .7f) };
            var nodes = new GameObject[] { new GameObject("Forest 04_06"), new GameObject("Forest 05_06") };
            var shared = new List<Object>();
            var report = new List<string> { "id,tile_x,tile_z,x_m,y_m,z_m,crown_radius_m,prototype,height_m,layer" };
            try
            {
                foreach (var root in nodes) String(root.AddComponent<EnvironmentExclusion>(),
                    "reason", "Pilot forest visual, with a few gameplay trunks and rocks as heat/vision occluders.");
                var trail = ForestMaterial("Trail", Textures + "MeadowSoil_Albedo.png", new Color(.95f,.88f,.72f,.94f));
                var channel = ChannelMaterial();
                shared.AddRange(new[] { trail, channel });
                BakeForestSurfaces(field, nodes, path, dryWidth, trail);
                BuildChannelVisual(field, nodes[1].transform, channel);

                var models = new[]
                {
                    ForestModel("Broadleaf A", MegaKit + "CommonTree_1.gltf", 7.3f, .022f),
                    ForestModel("Broadleaf B", MegaKit + "CommonTree_3.gltf", 7.1f, .022f),
                    ForestModel("Snow pine A", MegaKit + "Pine_1.gltf", 7.6f, .020f, snow: true),
                    ForestModel("Snow pine B", MegaKit + "Pine_3.gltf", 8.3f, .020f, snow: true),
                    ForestModel("Understory", MegaKit + "Bush_Common.gltf", 1.3f, .035f),
                    ForestModel("Grass tuft", MegaKit + "Grass_Common_Short.gltf", .65f, .030f),
                    ForestModel("Dry grass tuft", MegaKit + "Grass_Wispy_Short.gltf", .62f, .030f),
                    ForestModel("Rock", MegaKit + "Rock_Medium_2.gltf", .78f, .024f),
                    ForestModel("Log", Blox + "Log_A.fbx", .53f, .026f),
                    ForestModel("Stump", Blox + "Stump_A.fbx", .52f, .033f),
                    ForestModel("Cliff", Cliff + "SimplePolygon_LayeredCliffs.fbx", 4.1f, .022f, singlePiece: true)
                };
                var addedCanopy = new[]
                {
                    ForestModel("Gnarled elder", MegaKit + "TwistedTree_2.gltf", 13.3f, .019f),
                    ForestModel("Gnarled spreading tree", MegaKit + "TwistedTree_5.gltf", 10.4f, .019f),
                    ForestModel("Young roundleaf", MegaKit + "CommonTree_5.gltf", 4.3f, .026f)
                };
                var understory = new[]
                {
                    models[4],
                    ForestModel("Flowering understory", MegaKit + "Bush_Common_Flowers.gltf", 1.18f, .039f),
                    ForestModel("Shade shrub", StarterNature + "UNS_Bush.fbx", 1.29f, .046f, curatedMaterial:
                        LitForestMaterial("Shade shrub", StarterNature + "UNS_Bush_Leaves.png", new Color(.38f,.54f,.21f), true)),
                    ForestModel("Woodland tussock", StarterNature + "UNS_Grass.fbx", .46f, .032f, curatedMaterial:
                        LitForestMaterial("Woodland tussock", StarterNature + "UNS_Grass.png", new Color(.40f,.51f,.19f), true)),
                    ForestModel("Woodland mushrooms", StarterNature + "UNS_Mushroom_Patch.fbx", .27f, .034f, curatedMaterial:
                        LitForestMaterial("Woodland mushrooms", StarterNature + "UNS_Color_Palette.png", new Color(.91f,.86f,.79f), false))
                };
                shared.AddRange(models);
                shared.AddRange(addedCanopy);
                shared.AddRange(understory.Skip(1));
                PlaceTrees(field, nodes, path, models, report);
                PlaceUnderstory(field, nodes, path, models);
                PlaceGroveUnderstory(field, nodes, path, understory);
                PaintLandscapeFoliage(field, canonical.Definition, path, models.Take(4).Concat(addedCanopy).ToArray(),
                    anchors, report, shared);
                var pilotCatalog = RegisterLandscapeScenes(field, canonical);
                var registry = host.GetComponent<ForestPilotContent>();
                if (!registry) registry = host.gameObject.AddComponent<ForestPilotContent>();
                Set(registry, "world", world);
                Set(registry, "landscapeCatalog", pilotCatalog);
                Set(registry, "distantView", scene.GetRootGameObjects().SelectMany(root =>
                    root.GetComponentsInChildren<WorldDistantView>(true)).Single());
                Set(registry, "canonicalLook", world.GetComponent<TitanRouteTerrainLook>());
                Set(registry, "sourceWater", water.GetComponent<Renderer>());
                var navigationMarker = host.GetComponentsInChildren<MissionSite>(true)
                    .Single(site => site.Kind == MissionSiteKind.River);
                Set(registry, "sourceBridgeMarker", navigationMarker.GetComponent<Renderer>());
                Set(host, "forestPilot", registry);
                var proof = host.GetComponent<ForestPilotProbe>();
                if (!proof) proof = host.gameObject.AddComponent<ForestPilotProbe>();
                Set(proof, "host", host);
                SetPortraitCameras(proof, source, field);
                RegisterForestCells(nodes, registry, shared);
                RetireForestSurfacePreviews();

                string output = System.Environment.GetEnvironmentVariable("MOCHI_FOREST_BAKE_RECEIPT");
                if (!string.IsNullOrEmpty(output)) File.WriteAllLines(output, report);
            }
            finally { foreach (var root in nodes) Object.DestroyImmediate(root); }
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the forest pilot scene.");
            AssetDatabase.SaveAssets();
        }

        private static SplineContainer[] BuildForestSplines(ForestPilotTerrain field)
        {
            var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var existing = active.GetRootGameObjects().SingleOrDefault(root => root.name == "Forest pilot · trail alignment");
            if (existing)
            {
                var splines = existing.GetComponentsInChildren<SplineContainer>(true);
                if (splines.Length != 3) throw new InvalidDataException("Pilot requires the three authored splines.");
                return splines;
            }

            var holder = new GameObject("Forest pilot · trail alignment");
            return new[]
            {
                Add("Camp to east bank", new Vector2(2099.092f,4833.376f), new Vector2(2103,4828), new Vector2(2108.284f,4821.355f),
                    new Vector2(2101,4815), new Vector2(2095,4806), new Vector2(2090.607f,4796.607f), new Vector2(2088.485f,4794.485f)),
                Add("West bank to clearing", new Vector2(2071.515f,4777.515f), new Vector2(2062,4768), new Vector2(2053,4752),
                    new Vector2(2045,4738), new Vector2(2023,4731), new Vector2(1998,4730), new Vector2(1968.984f,4734.381f)),
                Add("Footpath to guard", new Vector2(2053,4752), new Vector2(2061,4748), new Vector2(2070.101f,4742.159f))
            };

            SplineContainer Add(string name, params Vector2[] points)
            {
                var child = new GameObject(name);
                child.transform.SetParent(holder.transform, false);
                var route = child.AddComponent<SplineContainer>();
                foreach (var point in points)
                {
                    var ground = field.Ground(point);
                    route.Spline.Add(new BezierKnot(new float3(ground.x, ground.y, ground.z)), TangentMode.AutoSmooth);
                }
                return route;
            }
        }

        private static void RetireForestSurfacePreviews()
        {
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(false);
            foreach (string name in new[]
            {
                "Turf.mat","Damp bank.mat","Cell_04_06_Meadow floor.asset",
                "Cell_05_06_Meadow floor.asset","Cell_05_06_Moist banks.asset"
            })
            {
                string path = ForestArt + "/" + name;
                if (!File.Exists(path)) continue;
                string guid = AssetDatabase.AssetPathToGUID(path);
                var entry = settings.FindAssetEntry(guid);
                if (entry != null)
                {
                    if (entry.parentGroup.Name != "ForestPilot_Common")
                        throw new InvalidOperationException("A preview surface has unexpected ownership: " + path);
                    settings.RemoveAssetEntry(guid);
                }
                if (!AssetDatabase.DeleteAsset(path)) throw new IOException("Could not retire " + path);
            }
            EditorUtility.SetDirty(settings);
        }

        private static void RegisterForestCells(GameObject[] nodes, ForestPilotContent registry, List<Object> assets)
        {
            var config = AddressableAssetSettingsDefaultObject.GetSettings(false);
            if (config == null) throw new InvalidOperationException("The v004 Addressables catalog is required.");
            var cells = Group("ForestPilot_Cells", BundledAssetGroupSchema.BundlePackingMode.PackSeparately);
            var palette = Group("ForestPilot_Common", BundledAssetGroupSchema.BundlePackingMode.PackTogether);
            foreach (var asset in assets)
            {
                var guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset));
                var current = config.FindAssetEntry(guid);
                if (current != null && current.parentGroup != palette) throw new InvalidOperationException("Shared prefab conflicts: " + asset.name);
                var entry = config.CreateOrMoveEntry(guid, palette);
                entry.address = "forest-pilot/common/" + asset.name;
            }

            string[] guidList = new string[2];
            for (int i = 0; i < nodes.Length; i++)
            {
                string name = $"Cell_{i+4:00}_06";
                string path = $"{ForestArt}/{name}.prefab";
                if (!PrefabUtility.SaveAsPrefabAsset(nodes[i], path)) throw new IOException("Cannot bake " + path);
                var guid = AssetDatabase.AssetPathToGUID(path);
                var holder = config.FindAssetEntry(guid);
                if (holder != null && holder.parentGroup != cells) throw new InvalidOperationException("Cell already belongs to another group.");
                var entry = config.CreateOrMoveEntry(guid, cells);
                entry.address = "forest-pilot/" + name;
                guidList[i] = guid;
            }
            Fields(registry, fields =>
            {
                fields.FindProperty("west").FindPropertyRelative("m_AssetGUID").stringValue = guidList[0];
                fields.FindProperty("east").FindPropertyRelative("m_AssetGUID").stringValue = guidList[1];
            });
            EditorUtility.SetDirty(config);
            EditorUtility.SetDirty(cells);
            EditorUtility.SetDirty(palette);

            AddressableAssetGroup Group(string name, BundledAssetGroupSchema.BundlePackingMode mode)
            {
                var group = config.FindGroup(name) ?? config.CreateGroup(name, false, false, false, null,
                    typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
                var schema = group.GetSchema<BundledAssetGroupSchema>();
                schema.BundleMode = mode;
                schema.BuildPath.SetVariableByName(config, AddressableAssetSettings.kLocalBuildPath);
                schema.LoadPath.SetVariableByName(config, AddressableAssetSettings.kLocalLoadPath);
                EditorUtility.SetDirty(schema);
                return group;
            }
        }
    }
}
