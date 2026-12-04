using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.PlayerMap.Runtime;
using MochiGrove.TitanMission.Integration;
using MochiGrove.TitanMission.Runtime;
using MochiGrove.World.Runtime;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    public static class TitanFeatureLabAuthoring
    {
        private const string Source = "Assets/MochiGrove/TitanMission/Content/Sandbox/TheBlueSandbox.unity";
        private const string Output = FeatureLabScenes.Folder;
        private static readonly Vector3 Spawn = new(0, 0, -6);

        [MenuItem("MochiGrove/Labs/Rebuild from The Blue Sandbox", false, 100)]
        public static void RebuildFromMenu()
        {
            if (!EditorApplication.isPlaying && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Generate();
        }

        public static void Generate()
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            Directory.CreateDirectory(Output);
            AssetDatabase.Refresh();
            try
            {
                for (int i = 0; i < FeatureLabScenes.Names.Length; i++)
                {
                    var scene = EditorSceneManager.OpenScene(Source);
                    BuildScene(scene, i);
                    if (!EditorSceneManager.SaveScene(scene, FeatureLabScenes.Path(i), saveAsCopy: true))
                        throw new IOException($"Could not save {FeatureLabScenes.Path(i)}");
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
                }
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (setup.Any(row => row.isLoaded && !string.IsNullOrEmpty(row.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        private static void BuildScene(Scene scene, int lab)
        {
            var host = scene.GetRootGameObjects().Select(root => root.GetComponent<TitanMissionHost>()).Single(x => x);
            var streamer = scene.GetRootGameObjects().Select(root => root.GetComponent<WorldStreamer>()).Single(x => x);
            var field = host.GetComponent<TitanV004Field>();
            var sandbox = host.GetComponent<TitanSandbox>();
            var environment = host.GetComponent<EnvironmentWorldHost>();
            var hostData = new SerializedObject(host);
            var fieldData = new SerializedObject(field);
            var sandboxData = new SerializedObject(sandbox);
            var envData = new SerializedObject(environment);

            var focus = Ref<Transform>(fieldData, "bootFocus");
            var spawn = Ref<Transform>(hostData, "fieldSpawn");
            var snow = Ref<Transform>(fieldData, "snowStart");
            var exit = Ref<Transform>(fieldData, "plainExit");
            var titan = Ref<Component>(hostData, "titan").transform;
            var egg = Ref<GameObject>(hostData, "egg");
            var horse = Ref<Transform>(hostData, "horse");
            var fire = Ref<Transform>(sandboxData, "fireView");
            var orb = new SerializedObject(Ref<Component>(sandboxData, "orb"));
            var audio = Ref<Component>(sandboxData, "worldAudio");
            var witnesses = host.GetComponentsInChildren<MissionWitnessView>(true)
                .ToDictionary(witness => witness.Identity);
            string[] ids = lab switch
            {
                0 => new[] { "trusted-route", "guard-route", "guard-companion" },
                1 => new[] { "guard-route", "civilian-farmers" },
                4 => new[] { "guard-route" },
                _ => Array.Empty<string>()
            };
            var selected = ids.Select(id => witnesses[id]).ToArray();
            var keep = new[] { spawn, snow, exit, titan, egg.transform, horse, fire,
                Ref<Transform>(orb, "orbView"), Ref<AudioSource>(orb, "audioSource").transform, audio.transform,
                Ref<Transform>(hostData, "projectiles"), Ref<Transform>(hostData, "staging") }
                .Concat(selected.Select(witness => witness.transform)).ToArray();
            foreach (Transform child in host.transform.Cast<Transform>().ToArray())
                if (!keep.Any(item => item == child || item.IsChildOf(child))) Object.DestroyImmediate(child.gameObject);
            foreach (var animal in host.GetComponentsInChildren<WildlifeActor>(true))
                Object.DestroyImmediate(animal.gameObject);
            orb.FindProperty("watchTargets").ClearArray();
            orb.ApplyModifiedPropertiesWithoutUndo();
            foreach (Transform child in streamer.transform.Cast<Transform>().ToArray())
                if (child != focus) Object.DestroyImmediate(child.gameObject);
            foreach (var component in streamer.GetComponents<MonoBehaviour>())
                if (component != streamer) Object.DestroyImmediate(component);
            spawn.position = snow.position = focus.position = Spawn;
            exit.position = Spawn + Vector3.forward * 24;
            titan.position = new Vector3(46, 0, 49);
            horse.position = new Vector3(-48, 0, 48);
            foreach (var renderer in titan.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            foreach (var collider in titan.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var renderer in horse.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            foreach (var collider in horse.GetComponentsInChildren<Collider>(true)) collider.enabled = false;

            hostData.Update();
            fieldData.Update();
            sandboxData.Update();
            envData.Update();
            var original = Ref<MissionTuning>(hostData, "tuning");
            var tuning = CopyAsset(original, $"L{lab + 1} Rules");
            var expedition = CopyAsset(original.expedition, "Lab Expedition");
            expedition.wildlife = Array.Empty<WildlifeSpawn>();
            expedition.mountOrigin = horse.position;
            EditorUtility.SetDirty(expedition);
            var tuningData = new SerializedObject(tuning);
            Set(tuningData, "layout", null);
            tuningData.ApplyModifiedPropertiesWithoutUndo();
            tuning.flow = null;
            tuning.expedition = expedition;
            tuning.sandboxNest = titan.position;
            tuning.eggSlots = new[] { new Vector3(1, 0, -2) };
            tuning.witnesses = new WitnessSchedule[selected.Length];
            for (int i = 0; i < selected.Length; i++)
            {
                var witness = selected[i];
                var route = JsonUtility.FromJson<WitnessSchedule>(JsonUtility.ToJson(original.witnesses.Single(x => x.id == ids[i])));
                if (lab == 0 && i == 2) route.role = WitnessRole.SeniorGuard;
                route.home = route.post = new Vector3((i - (selected.Length - 1) * .5f) * 4, 0, 1.5f);
                route.useReturnWaypoint = false;
                route.departure = 0;
                route.transit = lab == 4 ? 7 : .2f;
                route.fieldDuration = lab == 4 ? 2 : 899;
                route.recurrence = lab == 4 ? 16 : 900;
                if (lab == 4) route.home = new Vector3(-6, 0, 4);
                tuning.witnesses[i] = route;
                witness.transform.SetPositionAndRotation(route.home + Vector3.up * .86f, Quaternion.Euler(0, 180, 0));
                witness.name = lab == 0 && i == 0 ? "Training dummy" :
                    route.role == WitnessRole.SeniorGuard ? "Armoured soldier" :
                    route.Military ? lab == 0 ? "Unarmoured soldier" : "Soldier" : "Civilian";
                TintWitness(witness, route.role, lab == 0 && i == 0);
            }
            EditorUtility.SetDirty(tuning);

            Set(hostData, "tuning", tuning);
            ConfigureMap(Ref<MonoBehaviour>(hostData, "islandMap"));
            SetList(hostData, "witnesses", selected);
            hostData.FindProperty("wildlife").ClearArray();
            foreach (string property in new[] { "animationScout", "patrolRoutine", "civilianRoutine", "vendorRoutine", "vendorProfile" })
                Set(hostData, property, null);
            hostData.ApplyModifiedPropertiesWithoutUndo();

            fieldData.FindProperty("landscapes").ClearArray();
            fieldData.FindProperty("axisBoundsX").vector2Value = new Vector2(-58, 58);
            fieldData.FindProperty("axisBoundsZ").vector2Value = new Vector2(-58, 58);
            fieldData.FindProperty("snowExposure").floatValue = 12;
            fieldData.FindProperty("plainExposure").floatValue = 12;
            Set(fieldData, "iceDeck", null);
            Set(fieldData, "channel", null);
            fieldData.ApplyModifiedPropertiesWithoutUndo();

            foreach (string property in new[] { "reactiveWorld", "iceTilePrefab", "riverSupply", "riverChillSpell", "meadowGrass",
                         "groundScatter", "ambientPollenMaterial", "deliveryMarkerPrefab", "lightingProfile" })
                Set(sandboxData, property, null);
            var windProps = sandboxData.FindProperty("movableProps");
            for (int i = windProps.arraySize - 1; i >= 0; i--)
            {
                var prefab = windProps.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue;
                if (lab != 6 || !prefab || prefab.name != "EmptyCrate") windProps.DeleteArrayElementAtIndex(i);
            }
            sandboxData.FindProperty("weather").FindPropertyRelative("startHour").floatValue = lab == 4 ? 1 : 10;
            sandboxData.ApplyModifiedPropertiesWithoutUndo();
            CreateGround(streamer, focus, Ref<EnvironmentalSimulationProfile>(envData, "simulationProfile").Spacing * 2);

            var props = new GameObject("Lab specimens").transform;
            var specimens = new List<ReactiveMatter>();
            var markers = new List<Transform>();
            Transform campfire = null, torchTip = null, tabbyVisual = null;
            ThermalSourceProfile torchHeat = null;
            if (lab is 2 or 6) AddEnvironment(props, specimens, lab == 6);
            if (lab == 2)
            {
                campfire = Box(props, "Campfire", PrimitiveType.Cylinder, new Vector3(-1.4f, .2f, -3.8f),
                    new Vector3(1.05f, .2f, 1.05f), "Wood", new Color(.36f, .18f, .09f), true).transform;
                var pole = Box(props, "Torch", PrimitiveType.Cylinder, new Vector3(2.5f, .62f, -3.8f),
                    new Vector3(.16f, .62f, .16f), "Wood", new Color(.36f, .18f, .09f), true);
                var tip = Box(pole.transform, "Torch flame", PrimitiveType.Sphere, new Vector3(2.5f, 1.27f, -3.8f),
                    new Vector3(1.5f, .18f, 1.5f), "Flame", new Color(1, .49f, .18f), false);
                tip.GetComponent<Renderer>().enabled = false;
                var emitter = tip.AddComponent<EnvironmentThermalEmitter>();
                torchTip = tip.transform;
                torchHeat = AssetDatabase.LoadAssetAtPath<ThermalSourceProfile>(
                    "Assets/MochiGrove/Environment/Authoring/Sources/HeatDevice.asset");
                var emitterData = new SerializedObject(emitter);
                Set(emitterData, "host", environment);
                Set(emitterData, "profile", torchHeat);
                emitterData.FindProperty("sourceGuid").stringValue = "ed9aa935cf074efda773cf53e464149a1";
                emitterData.FindProperty("emitting").boolValue = true;
                emitterData.ApplyModifiedPropertiesWithoutUndo();
                SetList(envData, "emitters", new[] { emitter });
            }
            if (lab == 3)
            {
                markers.Add(Spot(props, "A · Near", new Vector3(-3, 0, 2)));
                markers.Add(Spot(props, "B · Across the yard", new Vector3(6, 0, 8)));
                markers.Add(Spot(props, "C · Far edge", new Vector3(-9, 0, 12)));
                tabbyVisual = BuildTabby(props);
            }
            if (lab == 4) AddStealth(props);
            if (lab == 5) AddMagic(props, specimens);
            foreach (var mesh in props.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mesh.GetComponentInParent<ReactiveMatter>(true)) continue;
                var exclusion = new SerializedObject(mesh.gameObject.AddComponent<EnvironmentExclusion>());
                exclusion.FindProperty("reason").stringValue = "Lab fixture geometry. Reactive specimens have explicit material profiles.";
                exclusion.ApplyModifiedPropertiesWithoutUndo();
            }
            Set(envData, "sceneContent", props);
            envData.ApplyModifiedPropertiesWithoutUndo();

            var sun = scene.GetRootGameObjects().Select(node => node.GetComponent<Light>()).FirstOrDefault(light => light);
            if (sun)
            {
                sun.transform.rotation = Quaternion.Euler(44, -32, 0);
                sun.intensity = lab == 4 ? .35f : 1.25f;
                sun.shadows = LightShadows.Soft;
            }
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = lab == 4 ? new Color(.24f, .26f, .32f) : new Color(.65f, .7f, .8f);
            var labView = CreateOverlay(host, lab, campfire, markers, specimens);
            Set(labView, "torchTip", torchTip);
            Set(labView, "torchHeat", torchHeat);
            Set(labView, "tabbyVisual", tabbyVisual);
            labView.ApplyModifiedPropertiesWithoutUndo();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var node in root.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(node.gameObject);
        }

        private static void ConfigureMap(MonoBehaviour adapter)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color[size * size];
            for (int z = 0; z < size; z++)
                for (int x = 0; x < size; x++)
                    pixels[z * size + x] = x % 8 == 0 || z % 8 == 0 ? new Color(.31f, .42f, .35f) : new Color(.22f, .32f, .26f);
            texture.SetPixels(pixels);
            texture.Apply();
            var definition = SaveAsset("Local Map", ScriptableObject.CreateInstance<PlayerMapDefinition>());
            var data = new SerializedObject(definition);
            data.FindProperty("islandId").stringValue = "feature-lab";
            data.FindProperty("worldBounds").rectValue = new Rect(-58, -58, 116, 116);
            Set(data, "texture", SaveAsset("Local Map Grid", texture));
            data.ApplyModifiedPropertiesWithoutUndo();
            var map = new SerializedObject(adapter);
            Set(map, "definition", definition);
            map.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateGround(WorldStreamer streamer, Transform focus, double spacing)
        {
            const int resolution = 33;
            var grid = ScriptableObject.CreateInstance<IslandDefinition>();
            grid.Configure("feature-lab", 1, resolution, spacing, -1, 2);
            var definition = SaveAsset("Resident Grid", grid);
            var data = new TerrainData
            {
                heightmapResolution = resolution, alphamapResolution = 32, baseMapResolution = 32,
                size = new Vector3((float)definition.CellSize, definition.HeightRange, (float)definition.CellSize)
            };
            var color = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            color.SetPixels(Enumerable.Repeat(new Color(.37f, .46f, .36f), 4).ToArray());
            color.Apply();
            var layer = SaveAsset("Lab grass surface", new TerrainLayer
            {
                diffuseTexture = SaveAsset("Grass tint", color), tileSize = new Vector2(5, 5)
            });
            data.terrainLayers = new[] { layer };
            var weights = new float[32, 32, 1];
            for (int z = 0; z < 32; z++)
                for (int x = 0; x < 32; x++) weights[z, x, 0] = 1;
            data.SetAlphamaps(0, 0, weights);
            var heights = new float[resolution, resolution];
            for (int z = 0; z < resolution; z++)
                for (int x = 0; x < resolution; x++) heights[z, x] = .5f;
            data.SetHeights(0, 0, heights);
            var ground = Terrain.CreateTerrainGameObject(SaveAsset("Flat Terrain", data));
            ground.name = "Flat resident ground";
            ground.transform.SetParent(streamer.transform);
            ground.transform.position = definition.CellOrigin(Vector2Int.zero);
            var terrain = ground.GetComponent<Terrain>();
            terrain.materialTemplate = MaterialFor("Ground", Color.white, "Universal Render Pipeline/Terrain/Lit");
            var cell = ground.AddComponent<WorldCell>();
            cell.Configure(Vector2Int.zero, terrain, ground.GetComponent<TerrainCollider>(), new[] { "Meadow" });
            streamer.name = "Lab resident world";
            streamer.enabled = false;
            streamer.ConfigureResident(definition, cell, focus);
        }

        private static void TintWitness(MissionWitnessView witness, WitnessRole role, bool dummy)
        {
            bool senior = role == WitnessRole.SeniorGuard;
            bool soldier = senior || role == WitnessRole.Guard;
            var color = dummy ? new Color(.66f, .40f, .17f) : senior ? new Color(.32f, .52f, .67f) :
                soldier ? new Color(.68f, .30f, .23f) : new Color(.25f, .69f, .51f);
            var body = MaterialFor(witness.name, color);
            foreach (var renderer in witness.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterial = body;
            Vector3 at = witness.transform.position;
            if (dummy)
                Box(witness.transform, "Crossbar", PrimitiveType.Cube, at + Vector3.up * .16f,
                    new Vector3(1.15f, .15f, .18f), witness.name, color, false);
            else if (soldier)
            {
                Box(witness.transform, senior ? "Helmet" : "Cap", senior ? PrimitiveType.Sphere : PrimitiveType.Cylinder,
                    at + Vector3.up * .74f, new Vector3(.52f, senior ? .42f : .11f, .52f), witness.name, color, false);
                if (senior)
                    Box(witness.transform, "Shoulder plate", PrimitiveType.Cube, at + Vector3.up * .36f,
                        new Vector3(1.02f, .28f, .55f), "Steel", new Color(.50f, .63f, .74f), false);
            }
            else
                Box(witness.transform, "Wide brim", PrimitiveType.Cylinder, at + Vector3.up * .66f,
                    new Vector3(.72f, .065f, .72f), witness.name, color, false);
        }

        private static void AddEnvironment(Transform parent, List<ReactiveMatter> items, bool full)
        {
            Tree(parent, items, "Pine", new Vector3(-4, 0, -.7f), false);
            Tree(parent, items, "Snow-covered pine", new Vector3(-1.8f, 0, 1.7f), true);
            Tree(parent, items, "Broadleaf", new Vector3(1.3f, 0, 1.9f), false);
            Sample(parent, items, "Bush", "LiveFoliage", PrimitiveType.Sphere, new Vector3(3.4f, .4f, .1f),
                new Vector3(1.3f, .85f, 1.1f), new Color(.28f, .49f, .22f));
            Sample(parent, items, "Dry grass", "DryGrass", PrimitiveType.Cube, new Vector3(-4.2f, .06f, -3.3f),
                new Vector3(1.65f, .12f, 1.25f), new Color(.62f, .54f, .27f));
            Sample(parent, items, "Rock", "Stone", PrimitiveType.Sphere, new Vector3(4.8f, .45f, -1.8f),
                new Vector3(1.4f, .9f, 1), new Color(.50f, .53f, .55f));
            Sample(parent, items, "Snow patch", "Snow", PrimitiveType.Cube, new Vector3(-1.8f, .055f, .2f),
                new Vector3(1.7f, .11f, 1.35f), new Color(.88f, .95f, 1));
            Sample(parent, items, "Water pool", "Water", PrimitiveType.Cube, new Vector3(2.4f, .07f, -.97f),
                new Vector3(1.6f, .14f, 1.4f), new Color(.13f, .51f, .76f));
            if (!full) return;
            Sample(parent, items, "Ice", "Ice", PrimitiveType.Cube, new Vector3(-3, .07f, -2),
                new Vector3(1.5f, .14f, 1.4f), new Color(.51f, .83f, .90f));
            Sample(parent, items, "Mud", "Soil", PrimitiveType.Cube, new Vector3(.3f, .06f, -2.2f),
                new Vector3(1.75f, .12f, 1.35f), new Color(.30f, .21f, .15f));
        }

        private static void Tree(Transform parent, List<ReactiveMatter> items, string name, Vector3 point, bool snow)
        {
            Sample(parent, items, name, "Wood", PrimitiveType.Cylinder, point + Vector3.up * 1.15f,
                new Vector3(.44f, 1.15f, .44f), new Color(.40f, .25f, .13f));
            Box(parent, name + " crown", PrimitiveType.Sphere, point + Vector3.up * 2.35f,
                new Vector3(1.7f, name == "Broadleaf" ? 1.25f : 2.3f, 1.7f),
                snow ? "Snow" : "LiveFoliage", snow ? new Color(.81f, .9f, .96f) : new Color(.26f, .47f, .28f), false);
        }

        private static void AddStealth(Transform parent)
        {
            Box(parent, "Low stone cover", PrimitiveType.Cube, new Vector3(-2.2f, .65f, -1.9f),
                new Vector3(2.5f, 1.3f, .6f), "Stone", new Color(.50f, .53f, .55f), true);
            Box(parent, "Tall dark screen", PrimitiveType.Cube, new Vector3(3, 1.4f, 1),
                new Vector3(3, 2.8f, .55f), "Dark", new Color(.15f, .18f, .25f), true);
            Box(parent, "Wood noisy surface", PrimitiveType.Cube, new Vector3(1.3f, .06f, -3),
                new Vector3(2.4f, .12f, 2), "Wood boards", new Color(.54f, .37f, .20f), true);
            var light = new GameObject("Lit area").AddComponent<Light>();
            light.transform.SetParent(parent);
            light.transform.position = new Vector3(2.7f, 2.6f, -2.7f);
            light.type = LightType.Point;
            light.color = new Color(1f, .85f, .63f);
            light.range = 5;
            light.intensity = 3;
        }

        private static void AddMagic(Transform parent, List<ReactiveMatter> items)
        {
            string[] names = { "Ice", "Fire", "Shadow", "Earth", "Wind", "Light", "Water" };
            string[] profiles = { "Water", "Wood", "Stone", "Soil", "LiveFoliage", "Stone", "DryGrass" };
            Color[] colors = { new(.39f,.85f,1), new(1,.45f,.24f), new(.60f,.48f,1),
                new(.79f,.58f,.32f), new(.40f,.88f,.66f), new(1,.88f,.49f), new(.23f,.62f,1) };
            for (int i = 0; i < names.Length; i++)
                Sample(parent, items, names[i], profiles[i], PrimitiveType.Cube, new Vector3((i - 3) * 1.55f, .55f, .5f),
                    new Vector3(1.02f, 1.1f, .85f), colors[i]);
        }

        private static void Sample(Transform parent, List<ReactiveMatter> items, string name, string material,
            PrimitiveType type, Vector3 point, Vector3 size, Color color)
        {
            var node = Box(parent, name, type, point, size, "Specimen " + name, color, true);
            material = material switch { "LiveFoliage" => "Shrub", "DryGrass" => "Grass", _ => material };
            var profile = AssetDatabase.LoadAssetAtPath<ReactiveMaterialProfile>(
                $"Assets/MochiGrove/TitanMission/Content/Sandbox/Materials/{material}.asset");
            if (!profile) throw new InvalidOperationException("Missing reactive profile " + material);
            var caption = new GameObject("Label anchor").transform;
            caption.SetParent(node.transform);
            caption.position = point + Vector3.up * (Mathf.Max(.42f, size.y * .5f) + .15f);
            var sample = node.AddComponent<ReactiveMatter>();
            sample.Configure(profile, node.GetComponent<Collider>(), node.transform, caption, permanent: true);
            items.Add(sample);
        }

        private static Transform Spot(Transform parent, string name, Vector3 point)
        {
            var node = Box(parent, name, PrimitiveType.Cylinder, point + Vector3.up * .12f,
                new Vector3(.64f, .12f, .64f), "Marker", new Color(.93f, .73f, .25f), false);
            return node.transform;
        }

        private static Transform BuildTabby(Transform parent)
        {
            var visual = new GameObject("Tabby silhouette").transform;
            visual.SetParent(parent, false);
            Color color = new(.94f, .56f, .23f);
            Box(visual, "Body", PrimitiveType.Sphere, new Vector3(0, -.45f, 0),
                new Vector3(.46f, .5f, .71f), "Tabby ochre", color, false);
            Box(visual, "Head", PrimitiveType.Sphere, new Vector3(0, -.18f, .29f),
                new Vector3(.43f, .42f, .40f), "Tabby ochre", color, false);
            for (int side = -1; side <= 1; side += 2)
            {
                var ear = Box(visual, "Ear", PrimitiveType.Cube, new Vector3(.14f * side, .01f, .32f),
                    new Vector3(.13f, .17f, .13f), "Tabby ochre", color, false);
                ear.transform.localRotation = Quaternion.Euler(0, 0, -22 * side);
            }
            var tail = Box(visual, "Tail", PrimitiveType.Capsule, new Vector3(0, -.29f, -.39f),
                new Vector3(.105f, .26f, .105f), "Tabby ochre", color, false);
            tail.transform.localRotation = Quaternion.Euler(42, 0, 0);
            visual.gameObject.SetActive(false);
            return visual;
        }

        private static SerializedObject CreateOverlay(TitanMissionHost host, int number, Transform fire, List<Transform> markers,
            List<ReactiveMatter> samples)
        {
            var canvas = new GameObject("Lab overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvas.transform.SetParent(host.transform, false);
            var hud = canvas.GetComponent<Canvas>();
            hud.renderMode = RenderMode.ScreenSpaceOverlay;
            hud.sortingOrder = 50;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            var header = Label(canvas.transform, "Lab controls", new Vector2(450, 34), new Vector2(14, -240), 16, false);
            var readings = Label(canvas.transform, "Diagnostics", new Vector2(450, 285), new Vector2(14, -279), 15, false);
            var labels = new TMP_Text[16];
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i] = Label(canvas.transform, $"World label {i + 1}",
                    number == 5 ? new Vector2(80, 25) : new Vector2(193, 38), Vector2.zero, 13, true);
                labels[i].transform.parent.gameObject.SetActive(false);
            }
            var guides = new LineRenderer[8];
            var lineMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{Output}/Guides.mat");
            if (!lineMaterial)
            {
                lineMaterial = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(lineMaterial, $"{Output}/Guides.mat");
            }
            for (int i = 0; i < guides.Length; i++)
            {
                var guide = new GameObject($"Guide {i + 1}").AddComponent<LineRenderer>();
                guide.transform.SetParent(host.transform);
                guide.sharedMaterial = lineMaterial;
                guide.widthMultiplier = .042f;
                guide.shadowCastingMode = ShadowCastingMode.Off;
                guide.receiveShadows = false;
                guide.enabled = false;
                guides[i] = guide;
            }
            var lab = host.gameObject.AddComponent<FeatureLab>();
            var binding = new SerializedObject(lab);
            binding.FindProperty("index").intValue = number;
            Set(binding, "font", AssetDatabase.LoadAssetAtPath<Font>("Assets/MochiGrove/PlayerUiArt/V2/Fonts/SourceSans3-Regular.ttf"));
            Set(binding, "campfire", fire);
            Set(binding, "header", header);
            Set(binding, "readings", readings);
            SetList(binding, "labels", labels);
            SetList(binding, "guides", guides);
            SetList(binding, "markers", markers);
            SetList(binding, "materials", samples);
            binding.ApplyModifiedPropertiesWithoutUndo();
            return binding;
        }

        private static TMP_Text Label(Transform parent, string name, Vector2 size, Vector2 origin, int fontSize, bool world)
        {
            var background = new GameObject(name, typeof(RectTransform), typeof(Image));
            background.transform.SetParent(parent, false);
            var rect = (RectTransform)background.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = world ? new Vector2(.5f, 0) : new Vector2(0, 1);
            rect.sizeDelta = size;
            rect.anchoredPosition = origin;
            var image = background.GetComponent<Image>();
            image.color = new Color(.055f, .082f, .12f, .94f);
            image.raycastTarget = false;
            var text = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            text.transform.SetParent(rect, false);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(9, 4);
            text.rectTransform.offsetMax = new Vector2(-9, -4);
            text.color = new Color(.96f, .95f, .92f);
            text.fontSize = fontSize;
            text.alignment = world ? TextAlignmentOptions.Center : TextAlignmentOptions.TopLeft;
            text.raycastTarget = false;
            return text;
        }

        private static GameObject Box(Transform parent, string name, PrimitiveType type, Vector3 center,
            Vector3 scale, string material, Color color, bool physics)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.position = center;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = MaterialFor(material, color);
            if (!physics) Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }

        private static Material MaterialFor(string name, Color color, string shader = "Universal Render Pipeline/Lit")
        {
            string path = $"{Output}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find(shader);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static T SaveAsset<T>(string name, T value) where T : Object
        {
            string path = $"{Output}/{name}.asset";
            value.name = name;
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset)
            {
                AssetDatabase.CreateAsset(value, path);
                return value;
            }
            EditorUtility.CopySerialized(value, asset);
            Object.DestroyImmediate(value);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static T CopyAsset<T>(T source, string name) where T : ScriptableObject =>
            SaveAsset(name, Object.Instantiate(source));

        private static T Ref<T>(SerializedObject data, string property) where T : Object =>
            (T)data.FindProperty(property).objectReferenceValue;

        private static void Set(SerializedObject data, string property, Object value) =>
            data.FindProperty(property).objectReferenceValue = value;

        private static void SetList<T>(SerializedObject data, string property, IReadOnlyList<T> values) where T : Object
        {
            var array = data.FindProperty(property);
            array.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}

