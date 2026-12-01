using System;
using System.IO;
using System.Linq;
using MochiGrove.Gameplay.Runtime.View;
using MochiGrove.Rpg.Runtime;
using MochiGrove.Rpg.Unity;
using MochiGrove.Training.Runtime;
using MochiGrove.World.Editor;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace MochiGrove.Rpg.Editor
{
    public static class RpgMeadowBuilder
    {
        public const string Root = "Assets/MochiGrove/Rpg";
        public const string ScenePath = Root + "/Scenes/RpgMeadow.unity";
        private const string TrainingScene = "Assets/MochiGrove/Training/Scenes/MeadowTraining.unity";

        public static void Open()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        public static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(ScenePath))
                throw new InvalidOperationException("Exit Play and preserve the existing authored RPG scene.");
            foreach (string folder in new[] { "Scenes", "Content", "Prefabs" })
                if (!AssetDatabase.IsValidFolder(Root + "/" + folder)) AssetDatabase.CreateFolder(Root, folder);
            if (!AssetDatabase.CopyAsset(TrainingScene, ScenePath))
                throw new IOException("Could not clone the existing Meadow scene.");
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var roots = scene.GetRootGameObjects();
                var training = roots.SelectMany(r => r.GetComponentsInChildren<TrainingEntry>(true)).Single();
                var ui = roots.SelectMany(r => r.GetComponentsInChildren<InputSystemUIInputModule>(true)).Single();
                var world = training.World;
                var definition = training.Definition;
                var bindings = (MochiGrove.Gameplay.Runtime.Input.GameplayInputBindings)
                    new SerializedObject(training).FindProperty("bindings").objectReferenceValue;
                var view = training.View;
                var host = training.gameObject;
                UnityEngine.Object.DestroyImmediate(roots.SelectMany(r => r.GetComponentsInChildren<TrainingHUD>(true)).Single().gameObject);
                UnityEngine.Object.DestroyImmediate(training);
                host.name = "RPG Host";
                world.enabled = false;
                var area = (GameObject)PrefabUtility.InstantiatePrefab(definition.Area.gameObject, scene);
                PrefabUtility.UnpackPrefabInstance(area, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                area.name = "Meadow House";
                area.transform.position = SitePosition(world.Definition, definition.SiteXZ);
                var house = area.GetComponent<TrainingAreaView>();
                var spawn = house.PlayerSpawn;
                var actors = house.Actors;
                var projectiles = house.Projectiles;
                var staging = house.Staging;
                UnityEngine.Object.DestroyImmediate(house);
                area.SetActive(true);
                world.SetFocus(spawn);
                var item = CreateItem();
                var catalog = ScriptableObject.CreateInstance<ItemCatalog>();
                Set(catalog, s =>
                {
                    var items = s.FindProperty("items"); items.arraySize = 1;
                    items.GetArrayElementAtIndex(0).objectReferenceValue = item;
                });
                AssetDatabase.CreateAsset(catalog, Root + "/Content/MeadowItems.asset");
                var actions = ScriptableObject.CreateInstance<InputActionAsset>();
                var map = actions.AddActionMap("Rpg");
                map.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
                map.AddAction("Inventory", InputActionType.Button, "<Keyboard>/i");
                map.AddAction("Scroll", InputActionType.PassThrough, "<Mouse>/scroll", expectedControlLayout: "Vector2");
                string actionPath = Root + "/Content/MeadowRpg.inputactions";
                File.WriteAllText(actionPath, actions.ToJson());
                UnityEngine.Object.DestroyImmediate(actions);
                AssetDatabase.ImportAsset(actionPath, ImportAssetOptions.ForceSynchronousImport);
                var entry = host.AddComponent<RpgEntry>();
                Set(entry, s =>
                {
                    Ref(s, "itemCatalog", catalog); Ref(s, "world", world); Ref(s, "spawn", spawn);
                    Ref(s, "actorRoot", actors); Ref(s, "projectiles", projectiles); Ref(s, "staging", staging);
                    Ref(s, "playerPrefab", definition.Player); Ref(s, "view", view); Ref(s, "gameplayBindings", bindings);
                    Ref(s, "rpgBindings", AssetDatabase.LoadAssetAtPath<InputActionAsset>(actionPath)); Ref(s, "uiInput", ui);
                });
                CreateTable(area.transform, item, area.GetComponentsInChildren<Renderer>().First().sharedMaterial, scene);
                RpgUiAuthoring.Build(entry);
                var verifier = host.AddComponent<RpgVerification>();
                Set(verifier, s => Ref(s, "entry", entry));
                entry.ValidateContent();
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save RPG scene.");
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        public static void BuildWindows()
        {
            string output = System.Environment.GetEnvironmentVariable("MOCHI_RPG_PLAYER_OUTPUT");
            if (string.IsNullOrWhiteSpace(output) || !Path.IsPathRooted(output))
                throw new InvalidOperationException("Set MOCHI_RPG_PLAYER_OUTPUT to a new output directory.");
            WorldPlayerBuild.BuildScene(output, ScenePath, "MochiGroveRpg.exe");
        }

        private static Vector3 SitePosition(IslandDefinition island, Vector2 site)
        {
            var point = new Vector3(site.x, 0, site.y);
            if (!island.TryGetCell(point, out var cell)) throw new InvalidOperationException("Meadow site outside the island.");
            var terrain = AssetDatabase.LoadAssetAtPath<TerrainData>($"Assets/MochiGrove/World/Generated/v004/Terrain/Cell_{cell.x:D2}_{cell.y:D2}.asset");
            var origin = island.CellOrigin(cell);
            point.y = origin.y + terrain.GetInterpolatedHeight((point.x - origin.x) / (float)island.CellSize,
                (point.z - origin.z) / (float)island.CellSize);
            return point;
        }

        private static ItemDefinition CreateItem()
        {
            const int size = 48;
            var image = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 4; y < 44; y++)
                for (int x = 9; x < 39; x++)
                {
                    bool border = x < 12 || x > 35 || y < 7 || y > 40;
                    bool emblem = Math.Abs(x - 24) + Math.Abs(y - 25) < 8;
                    pixels[y * size + x] = border ? new Color32(130, 85, 43, 255) :
                        emblem ? new Color32(166, 63, 46, 255) : new Color32(250, 219, 148, 255);
                }
            image.SetPixels32(pixels); image.Apply();
            string iconPath = Root + "/Content/Blessing.png";
            File.WriteAllBytes(iconPath, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(iconPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(iconPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            Set(item, s =>
            {
                s.FindProperty("stableId").stringValue = "story.blessing";
                s.FindProperty("displayName").stringValue = "Lời chúc phúc";
                s.FindProperty("description").stringValue = "Vật chứng để mang đến gặp Quốc Vương.";
                Ref(s, "icon", AssetDatabase.LoadAssetAtPath<Sprite>(iconPath));
            });
            AssetDatabase.CreateAsset(item, Root + "/Content/Blessing.asset");
            return item;
        }

        private static void CreateTable(Transform area, ItemDefinition item, Material wood, Scene scene)
        {
            var table = new GameObject("Bàn nhận vật phẩm").transform;
            table.SetParent(area, false); table.localPosition = new Vector3(0, 0.3f, -17.15f);
            Box(table, "Tabletop", new Vector3(0, 0.85f, 0), new Vector3(1.35f, 0.12f, 0.70f), wood);
            foreach (float x in new[] { -0.55f, 0.55f })
                foreach (float z in new[] { -0.25f, 0.25f })
                    Box(table, "Leg", new Vector3(x, 0.42f, z), new Vector3(0.12f, 0.84f, 0.12f), wood);
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", new Color(1, 0.77f, 0.32f));
            AssetDatabase.CreateAsset(material, Root + "/Content/BlessingGold.mat");
            var root = new GameObject("Item Pickup");
            var visual = Box(root.transform, "Presentation", Vector3.zero, new Vector3(0.36f, 0.06f, 0.25f), material);
            UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
            var pickup = root.AddComponent<ItemPickup>();
            Set(pickup, s => { Ref(s, "item", item); Ref(s, "presentation", visual); });
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/ItemPickup.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            var placed = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            placed.transform.SetParent(table, false);
            placed.transform.localPosition = new Vector3(0, 0.98f, -0.07f);
            Set(placed.GetComponent<ItemPickup>(), s => s.FindProperty("sourceId").stringValue = "pickup.meadow.house.blessing");
            PrefabUtility.RecordPrefabInstancePropertyModifications(placed.GetComponent<ItemPickup>());
        }

        private static GameObject Box(Transform root, string name, Vector3 point, Vector3 scale, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.name = name;
            box.transform.SetParent(root, false); box.transform.localPosition = point; box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = material;
            return box;
        }

        internal static void Set(UnityEngine.Object target, Action<SerializedObject> configure)
        {
            var serialized = new SerializedObject(target);
            configure(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void Ref(SerializedObject fields, string name, UnityEngine.Object value) =>
            fields.FindProperty(name).objectReferenceValue = value;
    }
}
