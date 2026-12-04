using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.TitanMission.Integration;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        private const string ObjectContent = SandboxContent + "/WorldObjects";
        private const string MaterialProfilesDir = SandboxContent + "/Materials";
        private const string ForestArt = Content + "/ForestPilot/Baked/";
        private const string ForestVisual = Content + "/ForestPilot/Visual/";
        private const string UnsFolder = "Assets/ThirdParty/InnerverseInteractive/UltimateNatureStarter/";
        private const string BiomeKitFolder = "Assets/ThirdParty/Patch/BiomeKit/";
        private const string QuaterniusFolder = "Assets/ThirdParty/Quaternius/StylizedNatureMegaKitStandard/";
        private const string LandscapeKitFolder = "Assets/ThirdParty/Patch/TheBlueLandscape/";
        private const string GeneratedPlacements = "Reactive placements (generated)";

        public static void ConfigureReactiveWorld()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Close Play Mode before authoring.");
            if (!AssetDatabase.IsValidFolder(ObjectContent))
                AssetDatabase.CreateFolder(SandboxContent, "WorldObjects");
            if (!AssetDatabase.IsValidFolder(MaterialProfilesDir))
                AssetDatabase.CreateFolder(SandboxContent, "Materials");

            var scene = EditorSceneManager.OpenScene(SandboxScene, OpenSceneMode.Single);
            var host = scene.GetRootGameObjects().Select(item => item.GetComponent<TitanMissionHost>()).Single(item => item);
            var sandbox = host.GetComponent<TitanSandbox>();
            var world = scene.GetRootGameObjects().Select(item => item.GetComponent<WorldStreamer>()).Single(item => item);
            var originalFire = (Transform)new SerializedObject(sandbox).FindProperty("fireView").objectReferenceValue;
            var fire = SaveCombustionEffect(originalFire);
            ConfigureBurningPresentation();

            var grassFuel = Fuel("Dry Fine Fuel", 52, 5, true);
            var shrubFuel = Fuel("Dry Brush", 65, 8, true);
            var woodFuel = Fuel("Timber", 78, 18, false);
            var material = Required<EnvironmentalMaterialDefinition>(ThermalAssets + "Materials/TestWood.asset");

            EnsureFuelPrefab("Sapling", ForestArt + "Young roundleaf.prefab", material, woodFuel, fire,
                new Vector3(.7f, 4.5f, .7f), .83f, 65);
            EnsureFuelPrefab("Tree", ForestArt + "Gnarled spreading tree.prefab", material, woodFuel, fire,
                new Vector3(1.05f, 5.4f, 1.05f), 1.02f, 260);
            EnsureFuelPrefab("Spruce", ForestArt + "Starter spruce taper.prefab", material, woodFuel, fire,
                new Vector3(.52f, 4.3f, .52f), .78f, 112);
            EnsureFuelPrefab("Log", ForestArt + "Log.prefab", material, woodFuel, fire, new Vector3(1.75f, .48f, .55f), 1);
            EnsureFuelPrefab("Stump", ForestArt + "Stump.prefab", material, woodFuel, fire, new Vector3(.68f, .65f, .68f), 1);
            BuildUnsGrassPrefab();
            BuildUnsShrubPrefab();
            BuildUnsSprucePrefab("TallSpruce", UnsFolder + "UNS_Spruce_01.fbx");
            BuildUnsSprucePrefab("PineSpruce", UnsFolder + "UNS_Spruce_02.fbx");
            BuildQuaterniusTreePrefab("OakTree", QuaterniusFolder + "CommonTree_1.gltf", 6.8f, 0.36f, 220f);
            BuildQuaterniusTreePrefab("BirchTree", QuaterniusFolder + "CommonTree_5.gltf", 6.4f, 0.32f, 190f);
            EnsureFuelPrefab("TwistedTree", ForestArt + "Gnarled elder.prefab", material, woodFuel, fire,
                new Vector3(.95f, 4.9f, .95f), 1.05f, 220);
            BuildExposedRootsPrefab();
            EnsureBoulder("Boulder", ForestVisual + "Layered moss boulder.prefab", new Vector3(1.1f, 1.05f, 1f), -0.36f);
            EnsureBoulder("CrackedBoulder", ForestVisual + "Cracked moss boulder.prefab", new Vector3(1.25f, 1.15f, 1.15f), -0.36f);
            EnsureBoulder("MossRockCluster", BiomeKitFolder + "boulder-field-cluster-08e364.glb", new Vector3(2.1f, 1.2f, 1.7f), -0.40f);
            EnsureBoulder("FernBoulder", BiomeKitFolder + "fern-covered-boulder-2e0375.glb", new Vector3(1.8f, 1.1f, 1.3f), -0.36f);
            EnsureBoulder("CoastalBoulder", BiomeKitFolder + "large-coastal-boulder-a2cab1.glb", new Vector3(2.1f, 1.3f, 1.5f), -0.48f);
            EnsureBoulder("CliffOutcrop", BiomeKitFolder + "large-coastal-boulder-a2cab1.glb", new Vector3(4.2f, 3.0f, 3.4f), -0.75f, 2.35f);

            EnsureUnderstoryClusterPrefab("WoodlandFern", LandscapeKitFolder + "fern_02_lod1.glb", new Vector3(1.15f, 0.72f, 1.15f), -0.12f, 1.05f, 3, 0.34f);
            EnsureUnderstoryClusterPrefab("FloweringBush", QuaterniusFolder + "Bush_Common_Flowers.gltf", new Vector3(1.25f, 0.95f, 1.25f), -0.12f, 0.92f, 1, 0f);
            EnsureUnderstoryClusterPrefab("BerryBush", BiomeKitFolder + "berry-bush-ee4812.glb", new Vector3(1.0f, 0.95f, 1.0f), -0.12f, 1.08f, 1, 0f);
            EnsureUnderstoryClusterPrefab("AzaleaBush", BiomeKitFolder + "azalea-bush-7bb14d.glb", new Vector3(1.05f, 0.95f, 1.05f), -0.12f, 1.02f, 1, 0f);
            EnsureUnderstoryClusterPrefab("MushroomCluster", BiomeKitFolder + "mushroom-679e55.glb", new Vector3(0.65f, 0.35f, 0.65f), -0.04f, 2.4f, 4, 0.22f);
            InfinigenPlaceholderFactory.EnsureAllPlaceholderPrefabs(ObjectContent);

            EnsureBoulder("TrailFence", BiomeKitFolder + "campground-rail-fence-run-524013.glb", new Vector3(2.0f, 1.05f, 0.35f), -0.22f);
            EnsureBoulder("TrailSign", BiomeKitFolder + "hand-painted-arrow-sign-883df2.glb", new Vector3(0.75f, 1.0f, 0.45f), -0.18f, 1.15f);
            EnsureBoulder("RuinColumn", BiomeKitFolder + "broken-stone-column-c91287.glb", new Vector3(1.4f, 2.2f, 1.4f), -0.42f);
            EnsureBoulder("RuinGable", BiomeKitFolder + "ruined-gable-end-834895.glb", new Vector3(3.6f, 5.0f, 3.4f), -0.55f);
            EnsureBoulder("FootBridge", BiomeKitFolder + "arched-foot-bridge-0da34f.glb", new Vector3(3.3f, 1.25f, 1.3f), -0.22f, 1.1f);

            AddCrateFuel("InfusedCrate", woodFuel, fire);
            AddCrateFuel("SupplyCrate", woodFuel, fire);
            var wind = Required<WindImpulseProfile>(SandboxContent + "/PushWind.asset");
            Mask(wind, "targetLayers", (1 << 0) | (1 << 2) | (1 << ActorLayer) | (1 << BlockerLayer));

            var envHost = host.GetComponent<EnvironmentWorldHost>();
            var steam = AssetDatabase.LoadAssetAtPath<GameObject>(ObjectContent + "/SteamWisps.prefab");
            if (envHost && steam) Set(envHost, "steamEffectPrefab", steam);
            if (envHost && fire) Set(envHost, "burningEffectPrefab", fire);
            var grassHeat = AssetDatabase.LoadAssetAtPath<ThermalSourceProfile>(ElementAssets + "/BurningFuelHeat.asset");
            if (envHost && grassHeat) Set(envHost, "grassFireHeat", grassHeat);

            var biomeSampler = CreateBiomeSampler(world.Definition);
            var profiles = BuildReactiveMaterialProfiles(material, fire);
            BindTerrainSurfaceProfiles(profiles);
            var palette = BuildVegetationPaletteProfile(profiles);
            CorridorPrefabDecorator.DecorateAll(palette, ObjectContent,
                new[] { "Assets/MochiGrove/World/BlueCorridor/Baked", "Assets/MochiGrove/World/BlueCorridor/Timberline" },
                pos => { var b = biomeSampler(new Vector2(pos.x, pos.z)); return (b.GrassSum, b.Snow); });

            var dressing = BuildWorldDressingProfile();
            PopulatePlayableMapCsv(world.Definition, host, dressing, biomeSampler);
            OptimizeWorldPerformanceAssets();

            var oldPlacement = host.transform.Find(GeneratedPlacements);
            if (!host.TryGetComponent<ReactiveWorldObjects>(out var reactive))
                reactive = host.gameObject.AddComponent<ReactiveWorldObjects>();
            else
            {
                var existingCells = new SerializedObject(reactive).FindProperty("cells");
                for (int i = 0; i < existingCells.arraySize; ++i)
                {
                    var root = existingCells.GetArrayElementAtIndex(i).FindPropertyRelative("contents").objectReferenceValue as Transform;
                    if (root && (!oldPlacement || root.parent != oldPlacement))
                        throw new InvalidOperationException("The scene already has hand-authored world-object cells.");
                }
            }
            if (oldPlacement) Object.DestroyImmediate(oldPlacement.gameObject);
            var placementRoot = new GameObject(GeneratedPlacements).transform;
            placementRoot.SetParent(host.transform, false);

            var cells = new Dictionary<Vector2Int, Transform>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string line in File.ReadLines(SandboxContent + "/ReactivePlacements.csv").Skip(1))
            {
                string[] row = line.Split(',');
                if (row.Length != 6 || !ids.Add(row[0]) || row[1] != Path.GetFileName(row[1]))
                    throw new InvalidDataException("Invalid world-object placement " + line);
                var prefab = Required<GameObject>(ObjectContent + "/" + row[1] + ".prefab");
                float Number(int index) => float.Parse(row[index], CultureInfo.InvariantCulture);
                float px = Number(2), pz = Number(3);
                Vector3 point = GroundAt(world.Definition, new Vector2(px, pz));
                if (!world.Definition.TryGetCell(point, out var coordinate))
                    throw new InvalidDataException("World-object placement outside the island " + row[0]);
                float hdx = GroundAt(world.Definition, new Vector2(px + 1f, pz)).y - GroundAt(world.Definition, new Vector2(px - 1f, pz)).y;
                float hdz = GroundAt(world.Definition, new Vector2(px, pz + 1f)).y - GroundAt(world.Definition, new Vector2(px, pz - 1f)).y;
                Vector3 terrainNormal = new Vector3(-hdx, 2f, -hdz).normalized;
                float slopeSink = Mathf.Clamp((1f - terrainNormal.y) * 1.6f, 0f, 0.55f);
                string placedType = row[1];
                if (placedType is "Tree" or "Sapling" or "Spruce" or "TallSpruce" or "PineSpruce" or "TwistedTree" or "OakTree" or "BirchTree")
                    point.y -= 0.24f + slopeSink;
                else if (placedType is "Boulder" or "CrackedBoulder" or "MossRockCluster" or "FernBoulder" or "CoastalBoulder" or "CliffOutcrop" or "InfinigenProxy_CliffLedge" or "RuinColumn" or "RuinGable")
                    point.y -= slopeSink;
                else if (placedType is "Log" or "Stump" or "ExposedRoots")
                    point.y -= 0.10f + slopeSink * 0.5f;
                if (!cells.TryGetValue(coordinate, out var parent))
                {
                    parent = new GameObject("World objects " + coordinate).transform;
                    parent.SetParent(placementRoot, false);
                    cells.Add(coordinate, parent);
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                instance.name = row[0];
                Quaternion rot = Quaternion.Euler(0, Number(4), 0);
                if (placedType is "Log" or "Stump" or "ExposedRoots" or "Boulder" or "CrackedBoulder" or "MossRockCluster" or "FernBoulder" or "WoodlandFern" or "MushroomCluster" or "InfinigenProxy_Monocot" or "InfinigenProxy_BroadleafHerb" or "InfinigenProxy_Pinecone")
                    rot = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, terrainNormal, 0.55f)) * rot;
                instance.transform.SetPositionAndRotation(point, rot);
                instance.transform.localScale = Vector3.one * Number(5);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                if (instance.TryGetComponent<WorldObjectIdentity>(out var ident))
                    String(ident, "instanceGuid", PlacementId(row[0]));
            }

            var serialized = new SerializedObject(reactive);
            var regions = serialized.FindProperty("cells");
            regions.arraySize = cells.Count;
            int index = 0;
            foreach (var (coordinate, root) in cells)
            {
                root.gameObject.SetActive(false);
                var row = regions.GetArrayElementAtIndex(index++);
                row.FindPropertyRelative("coordinate").vector2IntValue = coordinate;
                row.FindPropertyRelative("contents").objectReferenceValue = root;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Set(sandbox, "reactiveWorld", reactive);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the v004 Sandbox scene.");
            AssetDatabase.SaveAssets();
            Debug.Log($"[v004 world objects] {ids.Count} placements across {cells.Count} streamed cells (lazy ReactiveMatter + UNS flora).");
        }

        private static Dictionary<string, ReactiveMaterialProfile> BuildReactiveMaterialProfiles(
            EnvironmentalMaterialDefinition defaultSolid, GameObject firePrefab)
        {
            var woodBurnHeat = AssetDatabase.LoadAssetAtPath<ThermalSourceProfile>(ElementAssets + "/BurningFuelHeat.asset");
            var frostVfx = AssetDatabase.LoadAssetAtPath<GameObject>(ObjectContent + "/FrostCrystals.prefab");
            var smokeVfx = AssetDatabase.LoadAssetAtPath<GameObject>(ObjectContent + "/SmokePuff.prefab");
            var groundMat = AssetDatabase.LoadAssetAtPath<EnvironmentalMaterialDefinition>(ThermalAssets + "Materials/TestGround.asset");
            if (!groundMat) groundMat = defaultSolid;
            var waterMat = AssetDatabase.LoadAssetAtPath<EnvironmentalMaterialDefinition>(ThermalAssets + "Materials/TestWater.asset");
            if (!waterMat) waterMat = defaultSolid;

            ReactiveMaterialProfile Make(string assetName, EnvironmentalMaterialDefinition thermalMat,
                bool canBurn, double ignitionC, float burnSec, bool consumed, ThermalSourceProfile emitHeat,
                bool canFreeze, double freezeC, double thawC, bool canMelt, double meltC, bool absorbsWater,
                StateVisual[] visuals)
            {
                string path = MaterialProfilesDir + "/" + assetName + ".asset";
                var profile = EnsureAsset<ReactiveMaterialProfile>(path);
                Fields(profile, f =>
                {
                    f.FindProperty("thermalMaterial").objectReferenceValue = thermalMat;
                    f.FindProperty("canBurn").boolValue = canBurn;
                    f.FindProperty("ignitionCelsius").doubleValue = ignitionC;
                    f.FindProperty("burnSeconds").floatValue = burnSec;
                    f.FindProperty("consumedOnBurn").boolValue = consumed;
                    f.FindProperty("heatWhileBurning").objectReferenceValue = emitHeat;
                    f.FindProperty("canFreeze").boolValue = canFreeze;
                    f.FindProperty("freezeBelowCelsius").doubleValue = freezeC;
                    f.FindProperty("thawAboveCelsius").doubleValue = thawC;
                    f.FindProperty("canMelt").boolValue = canMelt;
                    f.FindProperty("meltAboveCelsius").doubleValue = meltC;
                    f.FindProperty("absorbsWater").boolValue = absorbsWater;
                    f.FindProperty("wetDrySeconds").floatValue = 22f;
                    var vis = f.FindProperty("visuals");
                    vis.arraySize = visuals.Length;
                    for (int i = 0; i < visuals.Length; i++)
                    {
                        var el = vis.GetArrayElementAtIndex(i);
                        el.FindPropertyRelative("state").enumValueIndex = (int)visuals[i].state;
                        el.FindPropertyRelative("tint").colorValue = visuals[i].tint;
                        el.FindPropertyRelative("transitionSpeed").floatValue = visuals[i].transitionSpeed > 0 ? visuals[i].transitionSpeed : 3f;
                        el.FindPropertyRelative("vfxPrefab").objectReferenceValue = visuals[i].vfxPrefab;
                        el.FindPropertyRelative("persistentVfx").boolValue = visuals[i].persistentVfx;
                        el.FindPropertyRelative("vfxScale").vector3Value = visuals[i].vfxScale;
                    }
                });
                EditorUtility.SetDirty(profile);
                return profile;
            }

            StateVisual[] BurnableVisuals(bool grassTint, Color charColor, Vector3 fireScale) => new[]
            {
                new StateVisual { state = MatterState.Wet, tint = new Color(0.68f, 0.74f, 0.76f, 1f), transitionSpeed = 4f },
                new StateVisual { state = MatterState.Frozen, tint = new Color(0.76f, 0.90f, 1.0f, 1f), transitionSpeed = 4f, vfxPrefab = frostVfx, persistentVfx = false, vfxScale = Vector3.one * 0.85f },
                new StateVisual { state = MatterState.Burning, tint = grassTint ? new Color(1.0f, 0.70f, 0.45f, 1f) : new Color(0.86f, 0.56f, 0.42f, 1f), transitionSpeed = 5f, vfxPrefab = firePrefab, persistentVfx = true, vfxScale = fireScale },
                new StateVisual { state = MatterState.Charred, tint = charColor, transitionSpeed = 4f, vfxPrefab = smokeVfx, persistentVfx = false, vfxScale = Vector3.one * 0.75f }
            };

            var map = new Dictionary<string, ReactiveMaterialProfile>(StringComparer.Ordinal)
            {
                ["Grass"] = Make("Grass", defaultSolid, true, 52, 5, true, woodBurnHeat, true, -1.0, 2.0, false, 0, true,
                    BurnableVisuals(true, new Color(0.22f, 0.20f, 0.16f, 1f), new Vector3(0.75f, 0.75f, 0.75f))),
                ["Shrub"] = Make("Shrub", defaultSolid, true, 65, 8, true, woodBurnHeat, true, -1.0, 2.0, false, 0, true,
                    BurnableVisuals(true, new Color(0.20f, 0.18f, 0.15f, 1f), new Vector3(0.95f, 0.95f, 0.95f))),
                ["Wood"] = Make("Wood", defaultSolid, true, 78, 22, false, woodBurnHeat, true, -1.0, 2.0, false, 0, true,
                    BurnableVisuals(false, new Color(0.24f, 0.20f, 0.17f, 1f), new Vector3(1.25f, 1.25f, 1.25f))),
                ["LeafCanopy"] = Make("LeafCanopy", defaultSolid, true, 68, 12, false, woodBurnHeat, true, -1.0, 2.0, false, 0, true,
                    BurnableVisuals(true, new Color(0.22f, 0.18f, 0.14f, 1f), new Vector3(1.1f, 1.1f, 1.1f))),
                ["Stone"] = Make("Stone", groundMat, false, 999, 1, false, null, true, -2.0, 1.0, false, 0, true, new[]
                {
                    new StateVisual { state = MatterState.Wet, tint = new Color(0.68f, 0.72f, 0.76f, 1f), transitionSpeed = 4f },
                    new StateVisual { state = MatterState.Frozen, tint = new Color(0.78f, 0.90f, 1.0f, 1f), transitionSpeed = 4f, vfxPrefab = frostVfx, persistentVfx = false, vfxScale = Vector3.one }
                }),
                ["Snow"] = Make("Snow", groundMat, false, 999, 1, false, null, true, -5.0, 1.0, true, 0.5, false, System.Array.Empty<StateVisual>()),
                ["Soil"] = Make("Soil", groundMat, false, 85, 4, false, null, true, -1.0, 2.0, false, 0, true, System.Array.Empty<StateVisual>()),
                ["Ice"] = Make("Ice", waterMat, false, 999, 1, false, null, false, -99, 99, true, 0.2, false, System.Array.Empty<StateVisual>()),
                ["Water"] = Make("Water", waterMat, false, 999, 1, false, null, true, 0.0, 0.5, false, 0, false, System.Array.Empty<StateVisual>()),
                ["Flesh"] = Make("Flesh", defaultSolid, true, 45, 6, false, null, true, 0.0, 2.0, false, 0, true, new[]
                {
                    new StateVisual { state = MatterState.Wet, tint = new Color(.68f, .76f, .9f, 1f), transitionSpeed = 4f },
                    new StateVisual { state = MatterState.Frozen, tint = new Color(.55f, .86f, 1f, 1f), transitionSpeed = 4f, vfxPrefab = frostVfx, persistentVfx = false, vfxScale = Vector3.one * 0.75f },
                    new StateVisual { state = MatterState.Burning, tint = new Color(1f, .62f, .42f, 1f), transitionSpeed = 4f, vfxPrefab = firePrefab, persistentVfx = true, vfxScale = Vector3.one * 0.75f }
                })
            };
            return map;
        }

        private static void BindTerrainSurfaceProfiles(Dictionary<string, ReactiveMaterialProfile> profiles)
        {
            var binding = AssetDatabase.LoadAssetAtPath<TerrainMaterialBinding>(ThermalAssets + "TerrainPhysicalMapping.asset");
            if (!binding) return;
            Fields(binding, f =>
            {
                var surfaces = f.FindProperty("surfaces");
                for (int i = 0; i < surfaces.arraySize; i++)
                {
                    var row = surfaces.GetArrayElementAtIndex(i);
                    string id = row.FindPropertyRelative("surfaceId").stringValue;
                    var profProp = row.FindPropertyRelative("surfaceProfile");
                    if (profProp == null) continue;
                    profProp.objectReferenceValue = id switch
                    {
                        "Snow" => profiles["Snow"],
                        "Rock" => profiles["Stone"],
                        "Meadow" or "Forest" or "Tundra" => profiles["Grass"],
                        _ => profiles["Soil"]
                    };
                }
            });
            EditorUtility.SetDirty(binding);
        }

        private static VegetationPaletteProfile BuildVegetationPaletteProfile(Dictionary<string, ReactiveMaterialProfile> profiles)
        {
            var palette = EnsureAsset<VegetationPaletteProfile>(SandboxContent + "/VegetationPalette.asset");
            var wood = profiles["Wood"];
            var grass = profiles["Grass"];
            var shrub = profiles["Shrub"];
            var stone = profiles["Stone"];

            var entries = new List<VegetationPaletteEntry>();
            void Add(string assetPath, ReactiveMaterialProfile profile, float lod, ShadowCastingMode shadow,
                bool addTrunk = false, bool disable = false)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (!go) return;
                entries.Add(new VegetationPaletteEntry
                {
                    sourcePrefab = go,
                    materialProfile = profile,
                    lodCullHeight = lod,
                    shadowCasting = shadow,
                    addTrunkCollider = addTrunk,
                    disableInstance = disable
                });
            }

            // WorldObjects prefabs — distant multi-tier LOD thresholds eliminate close pop-in.
            Add(ObjectContent + "/Sapling.prefab", wood, 0.002f, ShadowCastingMode.On);
            Add(ObjectContent + "/Tree.prefab", wood, 0.002f, ShadowCastingMode.On);
            Add(ObjectContent + "/OakTree.prefab", wood, 0.002f, ShadowCastingMode.On);
            Add(ObjectContent + "/BirchTree.prefab", wood, 0.002f, ShadowCastingMode.On);
            Add(ObjectContent + "/Spruce.prefab", wood, 0.002f, ShadowCastingMode.On);
            Add(ObjectContent + "/TallSpruce.prefab", wood, 0.002f, ShadowCastingMode.On);
            Add(ObjectContent + "/PineSpruce.prefab", wood, 0.002f, ShadowCastingMode.On);
            Add(ObjectContent + "/TwistedTree.prefab", wood, 0.002f, ShadowCastingMode.On);
            Add(ObjectContent + "/ExposedRoots.prefab", wood, 0.004f, ShadowCastingMode.Off);
            Add(ObjectContent + "/Dry Grass.prefab", grass, 0.006f, ShadowCastingMode.Off);
            Add(ObjectContent + "/Shrub.prefab", shrub, 0.004f, ShadowCastingMode.Off);
            Add(ObjectContent + "/WoodlandFern.prefab", grass, 0.006f, ShadowCastingMode.Off);
            Add(ObjectContent + "/FloweringBush.prefab", shrub, 0.004f, ShadowCastingMode.Off);
            Add(ObjectContent + "/BerryBush.prefab", shrub, 0.004f, ShadowCastingMode.Off);
            Add(ObjectContent + "/AzaleaBush.prefab", shrub, 0.004f, ShadowCastingMode.Off);
            Add(ObjectContent + "/MushroomCluster.prefab", grass, 0.006f, ShadowCastingMode.Off);
            Add(ObjectContent + "/Log.prefab", wood, 0.004f, ShadowCastingMode.Off);
            Add(ObjectContent + "/Stump.prefab", wood, 0.004f, ShadowCastingMode.Off);
            Add(ObjectContent + "/Boulder.prefab", stone, 0.003f, ShadowCastingMode.Off);
            Add(ObjectContent + "/CrackedBoulder.prefab", stone, 0.003f, ShadowCastingMode.Off);
            Add(ObjectContent + "/MossRockCluster.prefab", stone, 0.003f, ShadowCastingMode.Off);
            Add(ObjectContent + "/FernBoulder.prefab", stone, 0.003f, ShadowCastingMode.Off);
            Add(ObjectContent + "/CoastalBoulder.prefab", stone, 0.003f, ShadowCastingMode.On);
            Add(ObjectContent + "/CliffOutcrop.prefab", stone, 0.002f, ShadowCastingMode.On);
            Add(ObjectContent + "/TrailFence.prefab", wood, 0.004f, ShadowCastingMode.On);
            Add(ObjectContent + "/TrailSign.prefab", wood, 0.004f, ShadowCastingMode.On);
            Add(ObjectContent + "/RuinColumn.prefab", stone, 0.002f, ShadowCastingMode.On);
            Add(ObjectContent + "/RuinGable.prefab", stone, 0.002f, ShadowCastingMode.On);
            Add(ObjectContent + "/FootBridge.prefab", wood, 0.002f, ShadowCastingMode.On);
            Add(ObjectContent + "/InfinigenProxy_CliffLedge.prefab", stone, 0.002f, ShadowCastingMode.On);
            Add(ObjectContent + "/InfinigenProxy_Monocot.prefab", grass, 0.005f, ShadowCastingMode.Off);
            Add(ObjectContent + "/InfinigenProxy_BroadleafHerb.prefab", grass, 0.006f, ShadowCastingMode.Off);
            Add(ObjectContent + "/InfinigenProxy_Pinecone.prefab", wood, 0.008f, ShadowCastingMode.Off);

            // ForestPilot / Timberline prefabs
            foreach (string tree in new[]
            {
                "Broadleaf A.prefab", "Broadleaf B.prefab", "Gnarled elder.prefab", "Gnarled spreading tree.prefab",
                "Young roundleaf.prefab", "Starter spruce spread.prefab", "Starter spruce taper.prefab",
                "Snow pine A.prefab", "Snow pine B.prefab"
            })
                Add(ForestArt + tree, wood, 0.002f, ShadowCastingMode.On, addTrunk: true);

            Add(Corridor + "/Timberline/Palette/Rime spruce 1.glb", wood, 0.002f, ShadowCastingMode.On, addTrunk: true);
            Add(Corridor + "/Timberline/Palette/Rime spruce 2.glb", wood, 0.002f, ShadowCastingMode.On, addTrunk: true);
            Add(Corridor + "/Timberline/Palette/Rime spruce 3.glb", wood, 0.002f, ShadowCastingMode.On, addTrunk: true);

            Add(ForestArt + "Shade shrub.prefab", shrub, 0.004f, ShadowCastingMode.Off);
            Add(ForestArt + "Flowering understory.prefab", grass, 0.006f, ShadowCastingMode.Off);
            Add(ForestArt + "Starter wildflowers.prefab", grass, 0.006f, ShadowCastingMode.Off);
            Add(ForestArt + "Starter dead branch.prefab", wood, 0.004f, ShadowCastingMode.Off);
            Add(ForestArt + "Log.prefab", wood, 0.004f, ShadowCastingMode.Off);
            Add(ForestArt + "Stump.prefab", wood, 0.004f, ShadowCastingMode.Off);
            Add(ForestVisual + "Woodland fern.prefab", grass, 0.006f, ShadowCastingMode.Off);
            Add(ForestVisual + "Detailed bank grass.prefab", grass, 0.006f, ShadowCastingMode.Off);
            var boulderA = AssetDatabase.LoadAssetAtPath<GameObject>(ForestVisual + "Layered moss boulder.prefab");
            if (boulderA)
                entries.Add(new VegetationPaletteEntry
                {
                    sourcePrefab = boulderA, materialProfile = stone, lodCullHeight = 0.003f,
                    shadowCasting = ShadowCastingMode.Off, addSolidBoxCollider = true
                });
            var boulderB = AssetDatabase.LoadAssetAtPath<GameObject>(ForestVisual + "Cracked moss boulder.prefab");
            if (boulderB)
                entries.Add(new VegetationPaletteEntry
                {
                    sourcePrefab = boulderB, materialProfile = stone, lodCullHeight = 0.003f,
                    shadowCasting = ShadowCastingMode.Off, addSolidBoxCollider = true
                });
            Add("Assets/ThirdParty/Quaternius/StylizedNatureMegaKitStandard/Grass_Common_Short.gltf", grass, 0.006f, ShadowCastingMode.Off);
            Add("Assets/ThirdParty/Quaternius/StylizedNatureMegaKitStandard/Grass_Wispy_Short.gltf", grass, 0.006f, ShadowCastingMode.Off);
            Add(ForestArt + "Woodland tussock.prefab", grass, 0.006f, ShadowCastingMode.Off, disable: true);

            palette.entries = entries.ToArray();
            var cards = new List<Material>();
            var shortGrassMat = AssetDatabase.LoadAssetAtPath<Material>(Corridor + "/Timberline/Short grass.mat");
            var groundCoverMat = AssetDatabase.LoadAssetAtPath<Material>(Corridor + "/Baked/Ground cover.mat");
            var canopyMat = AssetDatabase.LoadAssetAtPath<Material>(Corridor + "/Baked/Canopy.mat");
            if (shortGrassMat) cards.Add(shortGrassMat);
            if (groundCoverMat) cards.Add(groundCoverMat);
            if (canopyMat) cards.Add(canopyMat);
            palette.cardMaterialsToDisable = cards.ToArray();
            palette.corridorWoodMaterial = AssetDatabase.LoadAssetAtPath<Material>(Corridor + "/Baked/Wood.mat");
            palette.woodProfile = wood;
            palette.corridorRockMaterial = AssetDatabase.LoadAssetAtPath<Material>(Corridor + "/Baked/Rock.mat");
            palette.stoneProfile = stone;
            EditorUtility.SetDirty(palette);
            return palette;
        }

        private static WorldDressingProfile BuildWorldDressingProfile()
        {
            var profile = EnsureAsset<WorldDressingProfile>(SandboxContent + "/WorldDressing.asset");
            profile.seed = 40042026;
            profile.minClearanceFromSpawn = 16f;
            profile.reservedZoneRadius = 6.5f;
            profile.maxSlopeCosine = 0.80f;

            string[] forestCompanions = { "WoodlandFern", "BerryBush", "AzaleaBush", "FloweringBush", "MushroomCluster", "Shrub", "FernBoulder", "Log", "Stump" };
            string[] pineCompanions = { "WoodlandFern", "MushroomCluster", "Boulder", "CrackedBoulder", "Stump" };

            profile.treeCategories = new[]
            {
                new WorldDressingCategory
                {
                    label = "Meadow Saplings",
                    prefabNames = new[] { "Sapling" },
                    minScale = 0.72f, maxScale = 1.02f,
                    clearance = 3.2f, occupiedRadius = 2.6f, weight = 0.9f,
                    allowInSnow = false, allowInBarren = false,
                    companionPrefabs = new[] { "WoodlandFern", "FloweringBush", "Shrub" },
                    minCompanions = 1, maxCompanions = 2
                },
                new WorldDressingCategory
                {
                    label = "Forest Broadleaf Canopy",
                    prefabNames = new[] { "OakTree", "BirchTree", "Tree", "TwistedTree" },
                    minScale = 0.95f, maxScale = 1.65f,
                    clearance = 5.0f, occupiedRadius = 4.1f, weight = 1.65f,
                    rootPrefabName = "ExposedRoots", rootChance = 0.45f, minScaleForRoots = 1.25f,
                    allowInSnow = false, allowInBarren = false,
                    companionPrefabs = forestCompanions,
                    minCompanions = 2, maxCompanions = 4
                },
                new WorldDressingCategory
                {
                    label = "Alpine & Conifer Stand",
                    prefabNames = new[] { "Spruce", "PineSpruce", "TallSpruce" },
                    minScale = 0.92f, maxScale = 1.72f,
                    clearance = 4.6f, occupiedRadius = 3.8f, weight = 1.3f,
                    rootPrefabName = "ExposedRoots", rootChance = 0.35f, minScaleForRoots = 1.25f,
                    allowInSnow = true, allowInBarren = false,
                    companionPrefabs = pineCompanions,
                    minCompanions = 1, maxCompanions = 2
                }
            };
            profile.rockCategories = new[]
            {
                new WorldDressingCategory
                {
                    label = "Small & Medium Boulders",
                    prefabNames = new[] { "Boulder", "CrackedBoulder" },
                    minScale = 0.72f, maxScale = 1.42f,
                    clearance = 2.2f, occupiedRadius = 1.8f, weight = 1.35f,
                    allowInSnow = true, allowInBarren = true,
                    minSlopeCosine = 0.72f
                },
                new WorldDressingCategory
                {
                    label = "Moss & Fern Boulders",
                    prefabNames = new[] { "MossRockCluster", "FernBoulder" },
                    minScale = 0.92f, maxScale = 1.48f,
                    clearance = 2.8f, occupiedRadius = 2.4f, weight = 1.0f,
                    allowInSnow = false, allowInBarren = false,
                    minSlopeCosine = 0.72f
                },
                new WorldDressingCategory
                {
                    label = "Coastal & High Ridge Boulders",
                    prefabNames = new[] { "CoastalBoulder", "CrackedBoulder" },
                    minScale = 1.20f, maxScale = 1.95f,
                    clearance = 3.0f, occupiedRadius = 2.5f, weight = 0.75f,
                    allowInSnow = true, allowInBarren = true,
                    minSlopeCosine = 0.72f
                }
            };
            profile.cliffCategories = new[]
            {
                new WorldDressingCategory
                {
                    label = "Macro Cliff Walls & Outcrops",
                    prefabNames = new[] { "CliffOutcrop", "CoastalBoulder" },
                    minScale = 1.15f, maxScale = 1.85f,
                    clearance = 4.4f, occupiedRadius = 3.8f, weight = 1.0f,
                    allowInSnow = true, allowInBarren = true,
                    minSlopeCosine = 0.72f
                }
            };
            profile.floraCategories = new[]
            {
                new WorldDressingCategory
                {
                    label = "Ferns & Forest Bushes",
                    prefabNames = new[] { "WoodlandFern", "FloweringBush", "BerryBush", "AzaleaBush", "Shrub" },
                    minScale = 0.86f, maxScale = 1.28f,
                    clearance = 1.65f, occupiedRadius = 1.4f, weight = 2.6f,
                    allowInSnow = false, allowInBarren = false
                },
                new WorldDressingCategory
                {
                    label = "Mushrooms & Deadwood",
                    prefabNames = new[] { "MushroomCluster", "Log", "Stump", "ExposedRoots" },
                    minScale = 0.85f, maxScale = 1.22f,
                    clearance = 1.9f, occupiedRadius = 1.6f, weight = 1.0f,
                    allowInSnow = false, allowInBarren = false
                }
            };
            profile.zones = new[]
            {
                new WorldDressingZone { label = "West Foothills", minX = 1030f, maxX = 1240f, minZ = 3860f, maxZ = 4050f, treeCount = 68, rockCount = 38, cliffCount = 12, floraCount = 110 },
                new WorldDressingZone { label = "Midland Ridge", minX = 1230f, maxX = 1460f, minZ = 4050f, maxZ = 4270f, treeCount = 56, rockCount = 36, cliffCount = 10, floraCount = 95 },
                new WorldDressingZone { label = "Pine Pass", minX = 1465f, maxX = 1690f, minZ = 4275f, maxZ = 4480f, treeCount = 54, rockCount = 34, cliffCount = 10, floraCount = 90 },
                new WorldDressingZone { label = "Highland Approach", minX = 1695f, maxX = 1885f, minZ = 4485f, maxZ = 4655f, treeCount = 48, rockCount = 34, cliffCount = 9, floraCount = 82 },
                new WorldDressingZone { label = "Timberline Approach", minX = 1890f, maxX = 1978f, minZ = 4660f, maxZ = 4780f, treeCount = 42, rockCount = 30, cliffCount = 8, floraCount = 68 },
                new WorldDressingZone { label = "Valley Clearing", minX = 1974f, maxX = 2046f, minZ = 4706f, maxZ = 4812f, treeCount = 44, rockCount = 32, cliffCount = 8, floraCount = 85 },
                new WorldDressingZone { label = "River Crossing", minX = 2036f, maxX = 2096f, minZ = 4732f, maxZ = 4795f, treeCount = 32, rockCount = 28, cliffCount = 6, floraCount = 70 },
                new WorldDressingZone { label = "Alder Run Glade", minX = 2078f, maxX = 2145f, minZ = 4796f, maxZ = 4854f, treeCount = 42, rockCount = 28, cliffCount = 8, floraCount = 78 }
            };
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static Material CreateUnsMaterial(string name, string texturePath, bool alphaClip, Color baseColor)
        {
            string matPath = ObjectContent + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            var tex = string.IsNullOrEmpty(texturePath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex) mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", 0.04f);
            mat.SetFloat("_Metallic", 0f);
            mat.enableInstancing = true;
            if (alphaClip)
            {
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", 0.42f);
                mat.SetFloat("_Cull", 0f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.renderQueue = (int)RenderQueue.AlphaTest;
            }
            else
            {
                mat.SetFloat("_AlphaClip", 0f);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.renderQueue = (int)RenderQueue.Geometry;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildUnsGrassPrefab()
        {
            var root = new GameObject("Dry Grass");
            try
            {
                root.layer = 2;
                var art = new GameObject("Presentation").transform;
                art.SetParent(root.transform, false);

                var grassFbx = Required<GameObject>(UnsFolder + "UNS_Grass.fbx");
                var flowerFbx = AssetDatabase.LoadAssetAtPath<GameObject>(UnsFolder + "UNS_Flower.fbx");
                var grassMat = CreateUnsMaterial("UNSGrassMat", UnsFolder + "UNS_Grass.png", true, new Color(0.54f, 0.72f, 0.34f));
                var flowerMat = CreateUnsMaterial("UNSFlowerMat", UnsFolder + "UNS_Flower.png", true, new Color(0.95f, 0.92f, 0.80f));

                Vector3[] offsets = { Vector3.zero, new Vector3(0.26f, 0, 0.14f), new Vector3(-0.24f, 0, 0.18f), new Vector3(0.06f, 0, -0.26f) };
                float[] yaws = { 12f, 108f, 224f, 305f };
                float[] scales = { 0.85f, 0.70f, 0.65f, 0.78f };
                for (int i = 0; i < offsets.Length; i++)
                {
                    var tuft = (GameObject)PrefabUtility.InstantiatePrefab(grassFbx, art);
                    tuft.transform.localPosition = offsets[i];
                    tuft.transform.localRotation = Quaternion.Euler(0, yaws[i], 0);
                    tuft.transform.localScale = Vector3.one * scales[i];
                    foreach (var r in tuft.GetComponentsInChildren<Renderer>(true))
                    {
                        r.sharedMaterial = grassMat;
                        r.shadowCastingMode = ShadowCastingMode.Off;
                    }
                }
                if (flowerFbx)
                {
                    var bloom = (GameObject)PrefabUtility.InstantiatePrefab(flowerFbx, art);
                    bloom.transform.localPosition = new Vector3(-0.12f, 0, -0.10f);
                    bloom.transform.localRotation = Quaternion.Euler(0, 48f, 0);
                    bloom.transform.localScale = Vector3.one * 0.55f;
                    foreach (var r in bloom.GetComponentsInChildren<Renderer>(true))
                    {
                        r.sharedMaterial = flowerMat;
                        r.shadowCastingMode = ShadowCastingMode.Off;
                    }
                }

                var col = root.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(1.1f, 0.55f, 1.1f);
                col.center = Vector3.up * 0.28f;
                var sway = root.AddComponent<ImpulseSway>();
                Set(sway, "visual", art);
                Fields(sway, f => f.FindProperty("impulsePerDegree").floatValue = 3.2f);
                String(root.AddComponent<WorldObjectIdentity>(), "instanceGuid", PlacementId("prefab/Dry Grass"));
                SaveWorldPrefab(root, "Dry Grass");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildUnsShrubPrefab()
        {
            var root = new GameObject("Shrub");
            try
            {
                root.layer = 2;
                var art = new GameObject("Presentation").transform;
                art.SetParent(root.transform, false);
                var bushFbx = Required<GameObject>(UnsFolder + "UNS_Bush.fbx");
                var bushMat = CreateUnsMaterial("UNSBushMat", UnsFolder + "UNS_Bush_Leaves.png", true, new Color(0.48f, 0.66f, 0.32f));
                var model = (GameObject)PrefabUtility.InstantiatePrefab(bushFbx, art);
                model.transform.localScale = Vector3.one * 0.78f;
                foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = bushMat;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
                var col = root.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(1.25f, 0.95f, 1.25f);
                col.center = Vector3.up * 0.48f;
                var sway = root.AddComponent<ImpulseSway>();
                Set(sway, "visual", art);
                Fields(sway, f => f.FindProperty("impulsePerDegree").floatValue = 4.0f);
                String(root.AddComponent<WorldObjectIdentity>(), "instanceGuid", PlacementId("prefab/Shrub"));
                SaveWorldPrefab(root, "Shrub");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildUnsSprucePrefab(string name, string fbxPath)
        {
            var root = new GameObject(name);
            try
            {
                root.layer = BlockerLayer;
                var art = new GameObject("Presentation").transform;
                art.SetParent(root.transform, false);
                art.localPosition = new Vector3(0f, -0.32f, 0f);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(Required<GameObject>(fbxPath), art);
                var needleMat = CreateUnsMaterial("UNSSpruceMat", UnsFolder + "UNS_Spruce_Tree_Branch.png", true, new Color(0.42f, 0.62f, 0.32f));
                var barkMat = CreateUnsMaterial("UNSBarkMat", UnsFolder + "UNS_Color_Palette.png", false, new Color(0.44f, 0.31f, 0.21f));
                foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        bool isLeaf = (mats[i] && mats[i].name.IndexOf("branch", StringComparison.OrdinalIgnoreCase) >= 0) ||
                                      (mats[i] && mats[i].name.IndexOf("leaf", StringComparison.OrdinalIgnoreCase) >= 0) ||
                                      i > 0;
                        mats[i] = isLeaf ? needleMat : barkMat;
                    }
                    r.sharedMaterials = mats;
                }
                var trunk = root.AddComponent<CapsuleCollider>();
                trunk.radius = 0.34f;
                trunk.height = 4.6f;
                trunk.center = Vector3.up * 2.3f;
                var topple = root.AddComponent<ToppleableObject>();
                Set(topple, "visualPivot", art);
                Fields(topple, v =>
                {
                    v.FindProperty("requiredImpulse").floatValue = 135f;
                    v.FindProperty("reach").floatValue = 4.3f;
                });
                var sway = root.AddComponent<ImpulseSway>();
                Set(sway, "visual", art);
                Fields(sway, f => f.FindProperty("impulsePerDegree").floatValue = 7f);
                String(root.AddComponent<WorldObjectIdentity>(), "instanceGuid", PlacementId("prefab/" + name));
                SaveWorldPrefab(root, name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildQuaterniusTreePrefab(string name, string gltfPath, float targetHeight, float trunkRadius, float resistance)
        {
            var artPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(gltfPath);
            if (!artPrefab) return;
            var root = new GameObject(name);
            try
            {
                root.layer = BlockerLayer;
                var art = new GameObject("Presentation").transform;
                art.SetParent(root.transform, false);
                art.localPosition = new Vector3(0f, -0.32f, 0f);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(artPrefab, art);
                foreach (var c in model.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                Bounds raw = ComputePrefabLocalBounds(root.transform, new Vector3(3f, targetHeight, 3f));
                float scale = targetHeight / Mathf.Max(0.5f, raw.size.y);
                model.transform.localScale = Vector3.one * scale;
                model.transform.localPosition = new Vector3(0f, -raw.min.y * scale, 0f);

                var modelRenderers = model.GetComponentsInChildren<Renderer>(true);
                var bbMesh = PatchElementMeshFactory.EnsureTreeBillboardMesh();
                var bbObj = new GameObject("TreeBillboardLOD1");
                bbObj.transform.SetParent(art, false);
                bbObj.transform.localScale = new Vector3(1f, targetHeight / 6.6f, 1f);
                bbObj.AddComponent<MeshFilter>().sharedMesh = bbMesh;
                var bbRenderer = bbObj.AddComponent<MeshRenderer>();
                bbRenderer.shadowCastingMode = ShadowCastingMode.Off;
                var trunkLodMat = CreateUnsMaterial("QuatTreeLodTrunkMat", null, false,
                    name == "BirchTree" ? new Color(0.82f, 0.80f, 0.76f) : new Color(0.42f, 0.30f, 0.20f));
                var canopyLodMat = CreateUnsMaterial("QuatTreeLod" + name + "Mat", null, false,
                    name == "BirchTree" ? new Color(0.46f, 0.66f, 0.24f) : new Color(0.28f, 0.50f, 0.20f));
                trunkLodMat.SetFloat("_Cull", 0f);
                canopyLodMat.SetFloat("_Cull", 0f);
                bbRenderer.sharedMaterials = new[] { trunkLodMat, canopyLodMat };
                var lodGroup = art.gameObject.AddComponent<LODGroup>();
                lodGroup.fadeMode = LODFadeMode.None;
                lodGroup.animateCrossFading = false;
                lodGroup.SetLODs(new[]
                {
                    new LOD(0.035f, modelRenderers),
                    new LOD(0.002f, new Renderer[] { bbRenderer })
                });
                lodGroup.RecalculateBounds();

                var trunk = root.AddComponent<CapsuleCollider>();
                trunk.radius = trunkRadius;
                trunk.height = targetHeight * 0.78f;
                trunk.center = Vector3.up * (trunk.height * 0.5f);
                var topple = root.AddComponent<ToppleableObject>();
                Set(topple, "visualPivot", art);
                Fields(topple, v =>
                {
                    v.FindProperty("requiredImpulse").floatValue = resistance;
                    v.FindProperty("reach").floatValue = trunk.height - trunk.radius;
                });
                var sway = root.AddComponent<ImpulseSway>();
                Set(sway, "visual", art);
                Fields(sway, f => f.FindProperty("impulsePerDegree").floatValue = 7f);
                String(root.AddComponent<WorldObjectIdentity>(), "instanceGuid", PlacementId("prefab/" + name));
                SaveWorldPrefab(root, name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildExposedRootsPrefab()
        {
            var root = new GameObject("ExposedRoots");
            try
            {
                var art = new GameObject("Presentation").transform;
                art.SetParent(root.transform, false);
                var branchFbx = Required<GameObject>(UnsFolder + "UNS_Branch.fbx");
                var woodMat = AssetDatabase.LoadAssetAtPath<Material>(ForestArt + "Leaf Blox Wood.mat");
                if (!woodMat) woodMat = CreateUnsMaterial("UNSRootWoodMat", UnsFolder + "UNS_Color_Palette.png", false, new Color(0.40f, 0.28f, 0.19f));
                for (int i = 0; i < 4; i++)
                {
                    var piece = (GameObject)PrefabUtility.InstantiatePrefab(branchFbx, art);
                    float yaw = i * 90f + 18f;
                    piece.transform.localPosition = Quaternion.Euler(0, yaw, 0) * Vector3.forward * 0.35f + Vector3.up * 0.08f;
                    piece.transform.localRotation = Quaternion.Euler(14f, yaw, 8f);
                    piece.transform.localScale = new Vector3(0.45f, 0.38f, 0.72f);
                    foreach (var r in piece.GetComponentsInChildren<Renderer>(true))
                    {
                        r.sharedMaterial = woodMat;
                        r.shadowCastingMode = ShadowCastingMode.Off;
                    }
                }
                var col = root.AddComponent<BoxCollider>();
                col.size = new Vector3(1.5f, 0.35f, 1.5f);
                col.center = Vector3.up * 0.15f;
                String(root.AddComponent<WorldObjectIdentity>(), "instanceGuid", PlacementId("prefab/ExposedRoots"));
                SaveWorldPrefab(root, "ExposedRoots");
            }
            finally { Object.DestroyImmediate(root); }
        }

        public static void OptimizeWorldPerformance()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Close Play Mode before optimizing.");
            OptimizeWorldPerformanceAssets();
            AssetDatabase.SaveAssets();
            Debug.Log("[World optimization] Updated prefab LODs, shadows, fire lights, and material instancing.");
        }

        private static void OptimizeWorldPerformanceAssets()
        {
            foreach (string matFolder in new[] { "Assets/MochiGrove/World/BlueCorridor", "Assets/MochiGrove/TitanMission/Content/ForestPilot" })
            {
                if (!Directory.Exists(matFolder)) continue;
                foreach (string matPath in Directory.GetFiles(matFolder, "*.mat", SearchOption.AllDirectories))
                {
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath.Replace('\\', '/'));
                    if (mat && !mat.enableInstancing)
                    {
                        mat.enableInstancing = true;
                        EditorUtility.SetDirty(mat);
                    }
                }
            }
        }

        private static Func<Vector2, WorldBiomeWeights> CreateBiomeSampler(MochiGrove.World.Runtime.IslandDefinition worldDef)
        {
            var cellAlphas = new Dictionary<Vector2Int, (TerrainData data, float[,,] weights, int[] idxMap)>();
            return pt =>
            {
                var probe = new Vector3(pt.x, 0f, pt.y);
                if (!worldDef.TryGetCell(probe, out var cell)) return new WorldBiomeWeights(1f, 0f, 0f, 0f, 0f);
                if (!cellAlphas.TryGetValue(cell, out var cached))
                {
                    var td = AssetDatabase.LoadAssetAtPath<TerrainData>($"{IslandAssets}/Terrain/Cell_{cell.x:D2}_{cell.y:D2}.asset");
                    if (!td || td.alphamapWidth < 1 || td.alphamapHeight < 1)
                    {
                        cellAlphas[cell] = default;
                        return new WorldBiomeWeights(1f, 0f, 0f, 0f, 0f);
                    }
                    var w = td.GetAlphamaps(0, 0, td.alphamapWidth, td.alphamapHeight);
                    var layers = td.terrainLayers;
                    int[] map = { -1, -1, -1, -1, -1 }; // Meadow, Forest, Snow, Rock, Sand/Arid
                    for (int i = 0; i < layers.Length; i++)
                    {
                        string lname = layers[i] ? layers[i].name : string.Empty;
                        if (lname.IndexOf("Meadow", StringComparison.OrdinalIgnoreCase) >= 0) map[0] = i;
                        else if (lname.IndexOf("Forest", StringComparison.OrdinalIgnoreCase) >= 0) map[1] = i;
                        else if (lname.IndexOf("Snow", StringComparison.OrdinalIgnoreCase) >= 0) map[2] = i;
                        else if (lname.IndexOf("Rock", StringComparison.OrdinalIgnoreCase) >= 0) map[3] = i;
                        else if (lname.IndexOf("Sand", StringComparison.OrdinalIgnoreCase) >= 0 || lname.IndexOf("Arid", StringComparison.OrdinalIgnoreCase) >= 0) map[4] = i;
                    }
                    cached = (td, w, map);
                    cellAlphas[cell] = cached;
                }
                if (!cached.data) return new WorldBiomeWeights(1f, 0f, 0f, 0f, 0f);
                var origin = worldDef.CellOrigin(cell);
                int ax = Mathf.Clamp(Mathf.FloorToInt((pt.x - origin.x) / (float)worldDef.CellSize * (cached.data.alphamapWidth - 1)), 0, cached.data.alphamapWidth - 1);
                int az = Mathf.Clamp(Mathf.FloorToInt((pt.y - origin.z) / (float)worldDef.CellSize * (cached.data.alphamapHeight - 1)), 0, cached.data.alphamapHeight - 1);
                float SampleLayer(int slot) => cached.idxMap[slot] >= 0 ? cached.weights[az, ax, cached.idxMap[slot]] : 0f;
                return new WorldBiomeWeights(SampleLayer(0), SampleLayer(1), SampleLayer(2), SampleLayer(3), SampleLayer(4));
            };
        }

        private static void PopulatePlayableMapCsv(
            MochiGrove.World.Runtime.IslandDefinition worldDef,
            TitanMissionHost host,
            WorldDressingProfile dressing,
            Func<Vector2, WorldBiomeWeights> sampleBiome)
        {
            string csvPath = SandboxContent + "/ReactivePlacements.csv";
            var kept = File.ReadLines(csvPath)
                .Where((line, idx) => idx == 0 ||
                    (!line.StartsWith("valley-", StringComparison.Ordinal) &&
                     !line.StartsWith("landmark-", StringComparison.Ordinal)))
                .ToList();

            var field = host.GetComponentInChildren<TitanV004Field>(true);
            var hostSo = new SerializedObject(host);
            var spawnTr = hostSo.FindProperty("fieldSpawn").objectReferenceValue as Transform;
            var titanComp = hostSo.FindProperty("titan").objectReferenceValue as TitanLure;
            var channel = field ? new SerializedObject(field).FindProperty("channel").objectReferenceValue as Transform : null;
            var reservedZones = new List<Vector2>
            {
                new Vector2(2070.1f, 4753f),
                new Vector2(2080f, 4786f),
                new Vector2(1113f, 3959f),
                new Vector2(1144.63f, 3924.31f)
            };
            if (spawnTr) reservedZones.Add(new Vector2(spawnTr.position.x, spawnTr.position.z));
            if (titanComp) reservedZones.Add(new Vector2(titanComp.transform.position.x, titanComp.transform.position.z));
            foreach (var w in host.GetComponentsInChildren<MissionWitnessView>(true))
                if (w) reservedZones.Add(new Vector2(w.transform.position.x, w.transform.position.z));

            bool InChannel(Vector3 ground)
            {
                if (!channel) return false;
                var local = channel.InverseTransformPoint(ground);
                return Mathf.Abs(local.x) < 0.55f && Mathf.Abs(local.z) < 0.55f;
            }

            Func<Vector3, bool> onTrail = BuildAuthoringTrailExclusionPredicate();

            var generated = InfinigenBiomeDistributor.BuildPlacementCsv(
                kept,
                dressing.zones,
                reservedZones,
                pt => GroundAt(worldDef, pt),
                pos => worldDef.TryGetCell(pos, out _),
                InChannel,
                onTrail,
                sampleBiome,
                dressing.seed,
                dressing.minClearanceFromSpawn,
                dressing.reservedZoneRadius);

            AppendCuratedLandmarks(generated, worldDef, reservedZones, InChannel);
            File.WriteAllLines(csvPath, generated);
        }

        private static Func<Vector3, bool> BuildAuthoringTrailExclusionPredicate()
        {
            var strips = new List<(Bounds bounds, Vector2[] a, Vector2[] b, Vector2[] c)>();
            string bakedDir = "Assets/MochiGrove/World/BlueCorridor/Baked";
            if (!Directory.Exists(bakedDir)) return _ => false;

            foreach (string file in Directory.GetFiles(bakedDir, "*.prefab"))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(file.Replace('\\', '/'));
                if (!prefab) continue;
                foreach (var mr in prefab.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!mr || !mr.enabled || !mr.sharedMaterial) continue;
                    string mn = mr.sharedMaterial.name;
                    if (mn.IndexOf("Trail", StringComparison.OrdinalIgnoreCase) < 0 &&
                        mn.IndexOf("Shoulder wash", StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    if (!mr.TryGetComponent<MeshFilter>(out var mf) || !mf.sharedMesh || !mf.sharedMesh.isReadable)
                        continue;
                    var verts = mf.sharedMesh.vertices;
                    var tris = mf.sharedMesh.triangles;
                    if (verts == null || tris == null || tris.Length < 3) continue;
                    int tc = tris.Length / 3;
                    var va = new Vector2[tc];
                    var vb = new Vector2[tc];
                    var vc = new Vector2[tc];
                    var tr = mr.transform;
                    Bounds wb = default;
                    for (int t = 0; t < tc; t++)
                    {
                        Vector3 p0 = tr.TransformPoint(verts[tris[t * 3]]);
                        Vector3 p1 = tr.TransformPoint(verts[tris[t * 3 + 1]]);
                        Vector3 p2 = tr.TransformPoint(verts[tris[t * 3 + 2]]);
                        va[t] = new Vector2(p0.x, p0.z);
                        vb[t] = new Vector2(p1.x, p1.z);
                        vc[t] = new Vector2(p2.x, p2.z);
                        if (t == 0) wb = new Bounds(p0, Vector3.zero); else wb.Encapsulate(p0);
                        wb.Encapsulate(p1);
                        wb.Encapsulate(p2);
                    }
                    strips.Add((wb, va, vb, vc));
                }
            }

            if (strips.Count == 0) return _ => false;
            const float margin = 0.90f;
            const float marginSq = margin * margin;
            return ground =>
            {
                float px = ground.x, pz = ground.z;
                for (int s = 0; s < strips.Count; s++)
                {
                    var st = strips[s];
                    if (px < st.bounds.min.x - margin || px > st.bounds.max.x + margin ||
                        pz < st.bounds.min.z - margin || pz > st.bounds.max.z + margin)
                        continue;
                    for (int t = 0; t < st.a.Length; t++)
                    {
                        Vector2 a = st.a[t], b = st.b[t], c = st.c[t];
                        float minX = Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - margin;
                        float maxX = Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + margin;
                        float minZ = Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - margin;
                        float maxZ = Mathf.Max(a.y, Mathf.Max(b.y, c.y)) + margin;
                        if (px < minX || px > maxX || pz < minZ || pz > maxZ) continue;
                        float d1 = (px - b.x) * (a.y - b.y) - (a.x - b.x) * (pz - b.y);
                        float d2 = (px - c.x) * (b.y - c.y) - (b.x - c.x) * (pz - c.y);
                        float d3 = (px - a.x) * (c.y - a.y) - (c.x - a.x) * (pz - a.y);
                        if (!((d1 < 0f || d2 < 0f || d3 < 0f) && (d1 > 0f || d2 > 0f || d3 > 0f))) return true;
                        if (PointToSegSq(px, pz, a, b) <= marginSq ||
                            PointToSegSq(px, pz, b, c) <= marginSq ||
                            PointToSegSq(px, pz, c, a) <= marginSq)
                            return true;
                    }
                }
                return false;
            };
        }

        private static float PointToSegSq(float px, float pz, Vector2 p0, Vector2 p1)
        {
            float dx = p1.x - p0.x, dz = p1.y - p0.y;
            float lenSq = dx * dx + dz * dz;
            float t = lenSq > 1e-6f ? Mathf.Clamp01(((px - p0.x) * dx + (pz - p0.y) * dz) / lenSq) : 0f;
            float qx = p0.x + dx * t - px;
            float qz = p0.y + dz * t - pz;
            return qx * qx + qz * qz;
        }

        private static void AppendCuratedLandmarks(
            List<string> rows,
            MochiGrove.World.Runtime.IslandDefinition worldDef,
            List<Vector2> reservedZones,
            Func<Vector3, bool> inChannel)
        {
            (string prefab, float x, float z, float yaw, float scale)[] specs =
            {
                ("TrailSign", 1132f, 3972f, 45f, 1.15f),
                ("TrailFence", 1128f, 3976f, 132f, 1.0f),
                ("RuinGable", 1178f, 3948f, 215f, 1.05f),
                ("RuinColumn", 1184f, 3944f, 48f, 1.10f),
                ("RuinColumn", 1295f, 4125f, 22f, 1.15f),
                ("RuinGable", 1365f, 4185f, 210f, 1.0f),
                ("RuinColumn", 1372f, 4192f, 84f, 0.95f),
                ("TrailSign", 1560f, 4365f, 40f, 1.15f),
                ("RuinGable", 1785f, 4565f, 165f, 1.05f),
                ("TrailFence", 1938f, 4712f, 52f, 1.0f),
                ("TrailSign", 2008f, 4748f, 35f, 1.15f),
                ("FootBridge", 2066f, 4778f, 128f, 1.15f)
            };

            int seq = 1;
            foreach (var s in specs)
            {
                var pt2 = new Vector2(s.x, s.z);
                if (!worldDef.TryGetCell(new Vector3(s.x, 0f, s.z), out _)) continue;
                bool tooClose = false;
                for (int i = 0; i < reservedZones.Count; i++)
                    if (Vector2.Distance(pt2, reservedZones[i]) < 12f) { tooClose = true; break; }
                if (tooClose) continue;
                Vector3 ground = GroundAt(worldDef, pt2);
                if (inChannel != null && inChannel(ground)) continue;

                float dx = GroundAt(worldDef, new Vector2(s.x + 1f, s.z)).y - GroundAt(worldDef, new Vector2(s.x - 1f, s.z)).y;
                float dz = GroundAt(worldDef, new Vector2(s.x, s.z + 1f)).y - GroundAt(worldDef, new Vector2(s.x, s.z - 1f)).y;
                Vector3 normal = new Vector3(-dx, 2f, -dz).normalized;
                if (normal.y < 0.72f) continue;

                rows.Add(FormattableString.Invariant($"landmark-{seq++:000},{s.prefab},{s.x:F2},{s.z:F2},{s.yaw:F0},{s.scale:F2}"));
            }
        }

        private static string PlacementId(string key)
        {
            using var algorithm = SHA256.Create();
            byte[] hash = algorithm.ComputeHash(Encoding.UTF8.GetBytes("TheBlue-v004/world-object/" + key));
            return new Guid(hash.AsSpan(0, 16)).ToString("N");
        }

        private static CombustibleMaterial Fuel(string name, double ignition, float seconds, bool consumed)
        {
            string path = ObjectContent + "/" + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<CombustibleMaterial>(path);
            if (asset) return asset;
            asset = ScriptableObject.CreateInstance<CombustibleMaterial>();
            AssetDatabase.CreateAsset(asset, path);
            Fields(asset, fields =>
            {
                fields.FindProperty("ignitionCelsius").doubleValue = ignition;
                fields.FindProperty("burnSeconds").floatValue = seconds;
                fields.FindProperty("consumed").boolValue = consumed;
            });
            return asset;
        }

        private static GameObject SaveCombustionEffect(Transform original)
        {
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(ObjectContent + "/Burning.prefab");
            if (saved) return saved;
            var instance = Object.Instantiate(original.gameObject);
            try
            {
                instance.SetActive(true);
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                foreach (var light in instance.GetComponentsInChildren<Light>(true))
                {
                    light.intensity *= .55f;
                    light.range *= .55f;
                    light.shadows = LightShadows.None;
                }
                return SaveWorldPrefab(instance, "Burning");
            }
            finally { Object.DestroyImmediate(instance); }
        }

        private static void EnsureFuelPrefab(string name, string art, EnvironmentalMaterialDefinition material,
            CombustibleMaterial fuel, GameObject fire, Vector3 size, float visualScale, float resistance = 0,
            bool flexibleCover = false)
        {
            string prefabPath = ObjectContent + "/" + name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath))
            {
                if (resistance > 0)
                {
                    var existingRoot = PrefabUtility.LoadPrefabContents(prefabPath);
                    try
                    {
                        var existingArt = existingRoot.transform.Find("Presentation");
                        if (existingArt)
                        {
                            existingArt.localPosition = new Vector3(0f, -0.32f, 0f);
                            PrefabUtility.SaveAsPrefabAsset(existingRoot, prefabPath);
                        }
                    }
                    finally { PrefabUtility.UnloadPrefabContents(existingRoot); }
                }
                return;
            }
            var root = new GameObject(name);
            try
            {
                bool tree = resistance > 0;
                if (flexibleCover) root.layer = 2;
                var artPivot = new GameObject("Presentation").transform;
                artPivot.SetParent(root.transform, false);
                if (tree) artPivot.localPosition = new Vector3(0f, -0.32f, 0f);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(Required<GameObject>(art), artPivot);
                model.transform.localPosition = Vector3.zero;
                model.transform.localScale *= visualScale;
                var geometry = tree ? (Collider)root.AddComponent<CapsuleCollider>() : root.AddComponent<BoxCollider>();
                if (geometry is CapsuleCollider trunk)
                {
                    trunk.radius = size.x * .5f;
                    trunk.height = size.y;
                    trunk.center = Vector3.up * size.y * .5f;
                    var topple = root.AddComponent<ToppleableObject>();
                    Set(topple, "visualPivot", artPivot);
                    Fields(topple, values =>
                    {
                        values.FindProperty("requiredImpulse").floatValue = resistance;
                        values.FindProperty("reach").floatValue = size.y - trunk.radius;
                    });
                }
                else if (geometry is BoxCollider box)
                {
                    box.size = size;
                    box.center = Vector3.up * size.y * .5f;
                    box.isTrigger = flexibleCover;
                }
                if (tree || flexibleCover)
                {
                    var sway = root.AddComponent<ImpulseSway>();
                    Set(sway, "visual", model.transform);
                    Fields(sway, values => values.FindProperty("impulsePerDegree").floatValue = tree ? 7 : 3.5f);
                }
                String(root.AddComponent<WorldObjectIdentity>(), "instanceGuid", PlacementId("prefab/" + name));
                SaveWorldPrefab(root, name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void EnsureBoulder(string name, string artPath, Vector3 fallbackSize, float sinkY = -0.24f, float visualScale = 1f)
        {
            var art = AssetDatabase.LoadAssetAtPath<GameObject>(artPath);
            if (!art) return;
            var root = new GameObject(name);
            try
            {
                root.layer = BlockerLayer;
                var artPivot = new GameObject("Presentation").transform;
                artPivot.SetParent(root.transform, false);
                artPivot.localPosition = new Vector3(0f, sinkY, 0f);
                artPivot.localScale = Vector3.one * visualScale;
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(art, artPivot);
                foreach (var c in visual.GetComponentsInChildren<Collider>(true))
                    c.enabled = false;

                Bounds fitted = ComputePrefabLocalBounds(root.transform, fallbackSize);
                var body = root.AddComponent<BoxCollider>();
                body.isTrigger = false;
                body.size = new Vector3(
                    Mathf.Max(0.55f, fitted.size.x * 0.90f),
                    Mathf.Max(0.45f, fitted.size.y * 0.88f),
                    Mathf.Max(0.55f, fitted.size.z * 0.90f));
                body.center = fitted.center;
                String(root.AddComponent<WorldObjectIdentity>(), "instanceGuid", PlacementId("prefab/" + name));
                SaveWorldPrefab(root, name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void EnsureUnderstoryClusterPrefab(string name, string artPath, Vector3 fallbackSize,
            float sinkY, float visualScale, int count, float clusterSpread)
        {
            var art = AssetDatabase.LoadAssetAtPath<GameObject>(artPath);
            if (!art) return;
            var root = new GameObject(name);
            try
            {
                root.layer = 2;
                var artPivot = new GameObject("Presentation").transform;
                artPivot.SetParent(root.transform, false);
                artPivot.localPosition = new Vector3(0f, sinkY, 0f);

                for (int i = 0; i < count; i++)
                {
                    var item = (GameObject)PrefabUtility.InstantiatePrefab(art, artPivot);
                    float ang = count > 1 ? i * (360f / count) + 19f : 0f;
                    float rad = count > 1 ? clusterSpread * (i == 0 ? 0.35f : 1.0f) : 0f;
                    item.transform.localPosition = Quaternion.Euler(0f, ang, 0f) * Vector3.forward * rad;
                    item.transform.localRotation = Quaternion.Euler(0f, ang + i * 37f, 0f);
                    item.transform.localScale = Vector3.one * (visualScale * (count > 1 ? 0.82f + (i % 3) * 0.14f : 1.0f));
                    foreach (var c in item.GetComponentsInChildren<Collider>(true))
                        c.enabled = false;
                    foreach (var r in item.GetComponentsInChildren<Renderer>(true))
                        r.shadowCastingMode = ShadowCastingMode.Off;
                }

                Bounds fitted = ComputePrefabLocalBounds(root.transform, fallbackSize);
                var col = root.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(
                    Mathf.Max(0.45f, fitted.size.x * 0.90f),
                    Mathf.Max(0.32f, fitted.size.y * 0.90f),
                    Mathf.Max(0.45f, fitted.size.z * 0.90f));
                col.center = fitted.center;
                var sway = root.AddComponent<ImpulseSway>();
                Set(sway, "visual", artPivot);
                Fields(sway, v => v.FindProperty("impulsePerDegree").floatValue = 3.5f);
                String(root.AddComponent<WorldObjectIdentity>(), "instanceGuid", PlacementId("prefab/" + name));
                SaveWorldPrefab(root, name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static Bounds ComputePrefabLocalBounds(Transform root, Vector3 fallbackSize)
        {
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            var combined = new Bounds();
            bool any = false;
            var corners = new Vector3[8];
            for (int i = 0; i < filters.Length; i++)
            {
                var mf = filters[i];
                if (!mf || !mf.sharedMesh) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Vector3 min = mb.min, max = mb.max;
                corners[0] = new Vector3(min.x, min.y, min.z);
                corners[1] = new Vector3(max.x, min.y, min.z);
                corners[2] = new Vector3(min.x, max.y, min.z);
                corners[3] = new Vector3(max.x, max.y, min.z);
                corners[4] = new Vector3(min.x, min.y, max.z);
                corners[5] = new Vector3(max.x, min.y, max.z);
                corners[6] = new Vector3(min.x, max.y, max.z);
                corners[7] = new Vector3(max.x, max.y, max.z);
                for (int c = 0; c < 8; c++)
                {
                    Vector3 wp = mf.transform.TransformPoint(corners[c]);
                    Vector3 lp = root.InverseTransformPoint(wp);
                    if (!any) { combined = new Bounds(lp, Vector3.zero); any = true; }
                    else combined.Encapsulate(lp);
                }
            }
            return any ? combined : new Bounds(Vector3.up * (fallbackSize.y * 0.45f), fallbackSize);
        }

        private static GameObject SaveWorldPrefab(GameObject root, string name)
        {
            var saved = PrefabUtility.SaveAsPrefabAsset(root, ObjectContent + "/" + name + ".prefab");
            return saved ? saved : throw new IOException("Could not save the world-object prefab " + name);
        }

        private static void AddCrateFuel(string name, CombustibleMaterial wood, GameObject fire)
        {
            string path = SandboxContent + "/" + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.GetComponent<CombustibleBody>()) return;
                var visual = root.GetComponentInChildren<Renderer>(true).transform;
                AddFuelView(root, visual, wood, fire, new Vector3(0, .48f, 0), .88f);
                if (!PrefabUtility.SaveAsPrefabAsset(root, path)) throw new IOException("Could not save fuel on " + name);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void AddFuelView(GameObject root, Transform visual, CombustibleMaterial fuel, GameObject fire,
            Vector3 offset, float effectScale)
        {
            var anchor = root.transform.Find("Combustion effect anchor");
            if (!anchor)
            {
                anchor = new GameObject("Combustion effect anchor").transform;
                anchor.SetParent(root.transform, false);
            }
            anchor.position = root.transform.TransformPoint(offset);
            anchor.localScale = Vector3.one * effectScale;
            var reaction = root.TryGetComponent<CombustibleBody>(out var found) ? found : root.AddComponent<CombustibleBody>();
            Set(reaction, "material", fuel);
            Set(reaction, "visualRoot", visual);
            Set(reaction, "fireAnchor", anchor);
            Set(reaction, "firePrefab", fire);
        }
    }
}
