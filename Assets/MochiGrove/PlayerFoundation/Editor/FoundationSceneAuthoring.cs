using System;
using System.IO;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Actor;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Presentation;
using MochiGrove.PlayerAvatar.Runtime;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Integration;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.PlayerMap.Runtime;
using MochiGrove.Training.Runtime;
using MochiGrove.World.Editor;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using static MochiGrove.PlayerFoundation.Editor.FoundationContentAuthoring;

namespace MochiGrove.PlayerFoundation.Editor
{
    public static class FoundationSceneAuthoring
    {
        public const string ScenePath = Root + "/Scenes/PlayerFoundation.unity";
        private const string Template = "Assets/MochiGrove/Training/Scenes/MeadowTraining.unity";

        [MenuItem("MochiGrove/Player Foundation/Open Demo")]
        public static void Open()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        public static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(ScenePath))
                throw new InvalidOperationException("Exit Play and preserve the existing Foundation scene.");

            string[] uiPaths = AssetDatabase.FindAssets("PlayerUi t:Prefab", new[] { "Assets/MochiGrove/PlayerUI" })
                .Select(AssetDatabase.GUIDToAssetPath).Where(path => Path.GetFileName(path) == "PlayerUi.prefab").ToArray();
            if (uiPaths.Length != 1) throw new InvalidOperationException("Expected one authored PlayerUi.prefab from UI/UX.");
            var uiPrefab = Required<GameObject>(uiPaths[0]);
            if (uiPrefab.GetComponentsInChildren<MonoBehaviour>(true).Count(value => value is IPlayerFoundationView) != 1)
                throw new InvalidOperationException("UI prefab needs exactly one IPlayerFoundationView.");
            var catalog = FoundationContentAuthoring.Create();
            var actions = Actions();
            var map = Required<PlayerMapDefinition>("Assets/MochiGrove/PlayerMap/Authoring/IslandV004Map.asset");
            var model = Required<GameObject>("Assets/MochiGrove/Training/Art/Knight/knight.glb");
            var podium = Required<GameObject>("Assets/MochiGrove/PlayerAvatar/Authoring/PreviewPodium.prefab");
            var clips = Required<CharacterClipSet>("Assets/MochiGrove/Training/Authoring/CharacterClips.asset");

            if (!AssetDatabase.IsValidFolder(Root + "/Scenes")) AssetDatabase.CreateFolder(Root, "Scenes");
            if (!AssetDatabase.CopyAsset(Template, ScenePath)) throw new IOException("Could not clone Meadow scene.");
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var roots = scene.GetRootGameObjects();
                var training = roots.SelectMany(root => root.GetComponentsInChildren<TrainingEntry>(true)).Single();
                var input = roots.SelectMany(root => root.GetComponentsInChildren<InputSystemUIInputModule>(true)).Single();
                var hud = roots.SelectMany(root => root.GetComponentsInChildren<TrainingHUD>(true)).Single();
                var hostObject = training.gameObject;
                var world = training.World;
                var definition = training.Definition;
                var view = training.View;
                var bindings = (GameplayInputBindings)new SerializedObject(training).FindProperty("bindings").objectReferenceValue;
                var player = CreatePlayerVariant(definition.Player, scene);
                FoundationFootstepAuthoring.PrepareKnight();
                UnityEngine.Object.DestroyImmediate(hud.gameObject);
                UnityEngine.Object.DestroyImmediate(training);
                hostObject.name = "Player Foundation Host";

                var area = (GameObject)PrefabUtility.InstantiatePrefab(definition.Area.gameObject, scene);
                PrefabUtility.UnpackPrefabInstance(area, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                area.name = "Foundation · Meadow Shelter";
                area.transform.position = SitePosition(world.Definition, definition.SiteXZ);
                var areaView = area.GetComponent<TrainingAreaView>();
                var spawn = areaView.PlayerSpawn;
                var actors = areaView.Actors;
                var projectiles = areaView.Projectiles;
                var staging = areaView.Staging;
                UnityEngine.Object.DestroyImmediate(areaView);
                area.SetActive(true);
                world.enabled = false;
                world.SetFocus(spawn);

                var warmth = Zone(area.transform, "Chỗ trú · E nghỉ", new Vector3(0, 1.2f, -20),
                    new Vector3(8, 3.5f, 9.65f), true, 0);
                var cold = Zone(area.transform, "Đồng cỏ lạnh", new Vector3(0, 1.2f, 5),
                    new Vector3(90, 45, 41), false, 72);
                AddSign(area.transform, spawn.localPosition + new Vector3(-1.7f, 1.8f, 3.9f));

                var mapBridge = hostObject.AddComponent<IslandMapAdapter>();
                Fields(mapBridge, s => Ref(s, "definition", map));
                var avatar = hostObject.AddComponent<EquipmentAvatarAdapter>();
                var mainVisual = hostObject.AddComponent<PlayerAvatarView>();
                var preview = hostObject.AddComponent<EquipmentAvatarPreview>();
                Fields(avatar, s =>
                {
                    Ref(s, "gameplayCamera", view.Camera); Ref(s, "gameplayView", mainVisual); Ref(s, "preview", preview);
                    Ref(s, "modelPrefab", model); Ref(s, "podiumPrefab", podium); Ref(s, "idle", clips.Idle);
                });

                var entry = hostObject.AddComponent<PlayerFoundationHost>();
                Fields(entry, s =>
                {
                    Ref(s, "catalog", catalog); Ref(s, "world", world); Ref(s, "spawn", spawn);
                    Ref(s, "actorRoot", actors); Ref(s, "projectiles", projectiles); Ref(s, "staging", staging);
                    Ref(s, "playerPrefab", player); Ref(s, "view", view); Ref(s, "gameplayBindings", bindings);
                    Ref(s, "foundationBindings", actions); Ref(s, "uiInput", input); Ref(s, "uiPrefab", uiPrefab);
                    Ref(s, "mapAdapter", mapBridge); Ref(s, "avatarAdapter", avatar);
                    Objects(s.FindProperty("zones"), new[] { warmth, cold });
                });
                var verify = hostObject.AddComponent<FoundationVerification>();
                FoundationAudioAuthoring.Attach(entry, FoundationAudioAuthoring.PrepareProfile());
                FoundationFootstepAuthoring.Attach(entry);
                FoundationMeadowAuthoring.Attach(world, verify);
                var target = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                target.name = "Mục tiêu tập phép";
                Vector2 targetXZ = definition.SiteXZ + new Vector2(0, -1);
                target.transform.position = SitePosition(world.Definition, targetXZ) + Vector3.up;
                target.transform.localScale = new Vector3(.75f, 1, .75f);
                var health = target.AddComponent<HealthReceiver>();
                var hurtbox = target.AddComponent<Hurtbox>();
                Fields(hurtbox, s => Ref(s, "receiver", health));
                Fields(verify, s => { Ref(s, "host", entry); Ref(s, "practiceHealth", health); Ref(s, "view", view); });
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not write Foundation scene.");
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
            string output = System.Environment.GetEnvironmentVariable("MOCHI_FOUNDATION_PLAYER_OUTPUT");
            if (string.IsNullOrWhiteSpace(output) || !Path.IsPathRooted(output))
                throw new InvalidOperationException("Set MOCHI_FOUNDATION_PLAYER_OUTPUT.");
            WorldPlayerBuild.BuildScene(output, ScenePath, "MochiGrovePlayerFoundation.exe");
        }

        public static void PrepareContent()
        {
            FoundationContentAuthoring.Create();
            Actions();
            AssetDatabase.SaveAssets();
        }

        private static GameplayActor CreatePlayerVariant(GameplayActor source, Scene scene)
        {
            string path = Content + "/FoundationPlayer.prefab";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset) return asset.GetComponent<GameplayActor>();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source.gameObject, scene);
            try
            {
                var receiver = instance.AddComponent<FoundationHealthReceiver>();
                var hurtbox = instance.AddComponent<Hurtbox>();
                Fields(hurtbox, s => Ref(s, "receiver", receiver));
                asset = PrefabUtility.SaveAsPrefabAsset(instance, path);
                if (!asset) throw new IOException("Could not save FoundationPlayer variant.");
                return asset.GetComponent<GameplayActor>();
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }

        private static Vector3 SitePosition(IslandDefinition island, Vector2 site)
        {
            var point = new Vector3(site.x, 0, site.y);
            if (!island.TryGetCell(point, out var cell)) throw new InvalidOperationException("Foundation site outside the island.");
            var terrain = Required<TerrainData>($"Assets/MochiGrove/World/Generated/v004/Terrain/Cell_{cell.x:D2}_{cell.y:D2}.asset");
            var origin = island.CellOrigin(cell);
            point.y = origin.y + terrain.GetInterpolatedHeight((point.x - origin.x) / (float)island.CellSize,
                (point.z - origin.z) / (float)island.CellSize);
            return point;
        }

        private static FoundationZone Zone(Transform parent, string name, Vector3 center, Vector3 size, bool shelter, float exposure)
        {
            var node = new GameObject(name);
            node.transform.SetParent(parent, false);
            node.transform.localPosition = center;
            var volume = node.AddComponent<BoxCollider>();
            volume.isTrigger = true;
            volume.size = size;
            var zone = node.AddComponent<FoundationZone>();
            Fields(zone, s =>
            {
                s.FindProperty("shelter").boolValue = shelter;
                s.FindProperty("exposure").floatValue = exposure;
            });
            return zone;
        }

        private static void AddSign(Transform parent, Vector3 position)
        {
            var sign = new GameObject("Shelter controls").AddComponent<TextMesh>();
            sign.transform.SetParent(parent, false);
            sign.transform.localPosition = position;
            sign.transform.localRotation = Quaternion.Euler(0, 180, 0);
            sign.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            sign.GetComponent<MeshRenderer>().sharedMaterial = sign.font.material;
            sign.fontSize = 58;
            sign.characterSize = .035f;
            sign.anchor = TextAnchor.MiddleCenter;
            sign.alignment = TextAlignment.Center;
            sign.text = "CHỖ TRÚ · E nghỉ\nRMB + Q vẽ phép";
        }
    }
}
