using System;
using System.IO;
using System.Linq;
using MochiGrove.NpcReaction.Runtime;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Integration;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.PlayerMap.Runtime;
using MochiGrove.TitanMission.Integration;
using MochiGrove.TitanMission.Runtime;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        private const string TitanModelAsset = SandboxContent + "/Art/BlueDemon.gltf";

        public static void UpgradeSandboxCanon()
        {
            var scene = EditorSceneManager.OpenScene(SandboxScene, OpenSceneMode.Single);
            var host = scene.GetRootGameObjects().Select(node => node.GetComponent<TitanMissionHost>()).Single(node => node);
            var settings = new SerializedObject(host);
            var tuning = (MissionTuning)settings.FindProperty("tuning").objectReferenceValue;
            var catalog = (FoundationCatalog)settings.FindProperty("playerCatalog").objectReferenceValue;
            var world = scene.GetRootGameObjects().Select(node => node.GetComponent<WorldStreamer>()).Single(node => node);
            var egg = (GameObject)settings.FindProperty("egg").objectReferenceValue;
            var orb = host.GetComponent<TitanScoutOrb>();
            var titan = (TitanLure)settings.FindProperty("titan").objectReferenceValue;
            var cooked = (FoundationItem)settings.FindProperty("cookedMeat").objectReferenceValue;
            // Survey in the snow belt on the north side of the same cell as the original spawn.
            tuning.sandboxNest = GroundAt(world.Definition, new Vector2(2130, 4840));
            WireScoutCatalog(catalog, cooked);
            Set(host, "sandboxEggTarget", egg.GetComponent<ReactionTarget>() ??
                ReactionTarget(egg.transform, "the-blue-egg", .12f));
            AddGuardColleague(host, orb, tuning, world.Definition);
            WireTitanModel(titan);
            WireFoundationView(scene, host);
            EditorUtility.SetDirty(tuning);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Failed to save the sandbox update.");
            AssetDatabase.SaveAssets();
        }

        private static void WireScoutCatalog(FoundationCatalog catalog, FoundationItem cooked)
        {
            const string path = SandboxContent + "/ScoutOrb.asset";
            var orb = AssetDatabase.LoadAssetAtPath<FoundationSpell>(path);
            if (!orb)
            {
                orb = ScriptableObject.CreateInstance<FoundationSpell>();
                String(orb, "id", "tuxedo-scout-orb-v1");
                String(orb, "displayName", "Quả cầu trinh sát");
                String(orb, "description", "Điều khiển quả cầu để quan sát. Esc trở về Tuxedo.");
                Fields(orb, spec =>
                {
                    spec.FindProperty("utility").boolValue = true;
                    spec.FindProperty("utilityMana").floatValue = 7;
                    spec.FindProperty("utilityCooldownSeconds").floatValue = 12;
                });
                AssetDatabase.CreateAsset(orb, path);
            }
            Set(orb, "icon", Required<Sprite>("Assets/MochiGrove/PlayerUiArt/Resources/PlayerUiArt/stat_mp.png"));
            if (!catalog.Spells.Contains(orb)) Array(catalog, "spells", catalog.Spells.Append(orb).ToArray());
            Fields(catalog, spec =>
            {
                var hotbar = spec.FindProperty("starterHotbar");
                WriteSlot(1, HotbarKind.Spell, orb.Id);
                WriteSlot(3, HotbarKind.Item, cooked.Id);
                var inventory = spec.FindProperty("starterInventory");
                for (int i = 0; i < inventory.arraySize; i++)
                {
                    var row = inventory.GetArrayElementAtIndex(i);
                    if (row.FindPropertyRelative("id").stringValue == "sandbox.lure-egg")
                        row.FindPropertyRelative("quantity").intValue = 1;
                }
                void WriteSlot(int index, HotbarKind kind, string id)
                {
                    var binding = hotbar.GetArrayElementAtIndex(index);
                    binding.FindPropertyRelative("kind").enumValueIndex = (int)kind;
                    binding.FindPropertyRelative("id").stringValue = id;
                }
            });
            var egg = Required<FoundationItem>(SandboxContent + "/LureEgg.asset");
            String(egg, "displayName", "Trứng của The Blue");
            String(egg, "description", "G đặt trên nền. E nhặt lại khi trứng còn nằm trên đất.");
            EditorUtility.SetDirty(catalog);
        }

        private static void WireFoundationView(Scene scene, TitanMissionHost host)
        {
            const string templatePath = "Assets/MochiGrove/PlayerFoundation/Scenes/PlayerFoundation.unity";
            Set(host, "foundationUiPrefab", Required<GameObject>("Assets/MochiGrove/PlayerUI/PlayerUi.prefab"));
            var map = host.GetComponent<IslandMapAdapter>();
            if (!map) map = host.gameObject.AddComponent<IslandMapAdapter>();
            Set(map, "definition", Required<PlayerMapDefinition>("Assets/MochiGrove/PlayerMap/Authoring/IslandV004Map.asset"));
            Set(host, "islandMap", map);
            if (scene.GetRootGameObjects().Any(root => root.GetComponentInChildren<EventSystem>(true))) return;

            var template = EditorSceneManager.OpenScene(templatePath, OpenSceneMode.Additive);
            try
            {
                var system = template.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<EventSystem>(true)).Single();
                var copy = Object.Instantiate(system.gameObject);
                copy.name = system.gameObject.name;
                SceneManager.MoveGameObjectToScene(copy, scene);
            }
            finally { EditorSceneManager.CloseScene(template, true); }
        }

        private static void AddGuardColleague(TitanMissionHost host, TitanScoutOrb orb, MissionTuning tuning, IslandDefinition island)
        {
            const string id = "guard-companion";
            if (tuning.witnesses.Any(route => route.id == id)) return;
            var guard = host.GetComponentsInChildren<MissionWitnessView>(true).Single(witness => witness.Identity == "guard-route");
            var route = tuning.witnesses.Single(entry => entry.id == guard.Identity);
            var post = GroundAt(island, new Vector2(route.post.x + 8, route.post.z - 3)) + Vector3.up * .86f;
            var colleague = new WitnessSchedule
            {
                id = id, label = "Lính đi cùng", role = WitnessRole.Guard, people = 1, post = post,
                home = route.home, returnWaypoint = route.returnWaypoint, useReturnWaypoint = route.useReturnWaypoint,
                departure = route.departure, transit = route.transit, reactionDelay = route.reactionDelay,
                recurrence = route.recurrence, fieldDuration = route.fieldDuration, health = route.health
            };
            tuning.witnesses = tuning.witnesses.Append(colleague).ToArray();
            var copy = Object.Instantiate(guard.gameObject, host.transform);
            copy.name = colleague.label;
            copy.transform.position = post;
            var witnessCopy = copy.GetComponent<MissionWitnessView>();
            String(witnessCopy, "witnessId", id);
            var target = copy.GetComponent<ReactionTarget>();
            String(target, "identity", id + "-scout");
            Array(host, "witnesses", host.GetComponentsInChildren<MissionWitnessView>(true));
            Array(orb, "watchTargets", host.GetComponentsInChildren<MissionWitnessView>(true)
                .Where(witness => tuning.witnesses.Any(entry => entry.id == witness.Identity && entry.Military))
                .Select(witness => witness.GetComponent<ReactionTarget>()).ToArray());
        }

        private static void WireTitanModel(TitanLure titan)
        {
            var model = titan.transform.Find("BlueDemon · preview");
            if (!model)
            {
                foreach (var child in titan.transform.Cast<Transform>())
                    if (child.GetComponent<Renderer>()) child.GetComponent<Renderer>().enabled = false;
                model = ((GameObject)PrefabUtility.InstantiatePrefab(Required<GameObject>(TitanModelAsset), titan.transform)).transform;
                model.name = "BlueDemon · preview";
                model.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                var renderers = model.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0) throw new InvalidOperationException("The Blue needs a rendered model.");
                Bounds volume = renderers[0].bounds;
                foreach (var piece in renderers) volume.Encapsulate(piece.bounds);
                if (volume.size.y < .1f) throw new InvalidOperationException("BlueDemon has no height.");
                model.localScale *= 7.8f / volume.size.y;
                volume = renderers[0].bounds;
                foreach (var piece in renderers) volume.Encapsulate(piece.bounds);
                model.position += Vector3.up * (titan.transform.position.y - volume.min.y);
            }

            var animator = model.GetComponentInChildren<Animator>(true);
            if (!animator) animator = model.gameObject.AddComponent<Animator>();
            const string controllerPath = SandboxContent + "/Art/BlueDemon.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (!controller)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                var clips = AssetDatabase.LoadAllAssetsAtPath(TitanModelAsset).OfType<AnimationClip>().ToArray();
                var states = controller.layers[0].stateMachine;
                foreach (string name in new[] { "Idle", "Walk", "Punch", "Death" })
                {
                    var clip = clips.FirstOrDefault(c => c.name == name);
                    if (!clip) throw new InvalidDataException("BlueDemon animation missing: " + name);
                    var state = states.AddState(name);
                    state.motion = clip;
                    if (name == "Idle") states.defaultState = state;
                }
            }
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            Set(titan, "sandboxAnimator", animator);
        }
    }
}
