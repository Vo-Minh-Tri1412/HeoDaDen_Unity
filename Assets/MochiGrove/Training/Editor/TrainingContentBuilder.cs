using System;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Actor;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Interaction;
using MochiGrove.Gameplay.Runtime.Movement;
using MochiGrove.Gameplay.Runtime.Presentation;
using MochiGrove.Gameplay.Runtime.Trajectory;
using MochiGrove.Training.Runtime;
using UnityEditor;
using UnityEngine;
namespace MochiGrove.Training.Editor
{
    public static class TrainingContentBuilder
    {
        public static TrainingDefinition Build()
        {
            var geometry = TrainingAssetFiles.CreateOnce(TrainingAssetFiles.Authoring + "/Trajectory.asset", ScriptableObject.CreateInstance<TrajectoryProfile>);
            var movement = TrainingAssetFiles.CreateOnce(TrainingAssetFiles.Authoring + "/Movement.asset", ScriptableObject.CreateInstance<CharacterMovementProfile>);
            var melee = TrainingAssetFiles.CreateOnce(TrainingAssetFiles.Authoring + "/Melee.asset", ScriptableObject.CreateInstance<MeleeDefinition>);
            var dodge = TrainingAssetFiles.CreateOnce(TrainingAssetFiles.Authoring + "/GroundDodge.asset", ScriptableObject.CreateInstance<DodgeDefinition>);
            var shortDodge = TrainingAssetFiles.CreateOnce(TrainingAssetFiles.Authoring + "/ShortDodge.asset", () =>
            {
                var profile = ScriptableObject.CreateInstance<DodgeDefinition>();
                var fields = new SerializedObject(profile);
                fields.FindProperty("distanceMetres").floatValue = 1.65f;
                fields.FindProperty("activeStartSeconds").floatValue = .05f;
                fields.FindProperty("activeEndSeconds").floatValue = .233333f;
                fields.FindProperty("motionSeconds").floatValue = .35f;
                fields.ApplyModifiedPropertiesWithoutUndo();
                return profile;
            });
            var drawing = TrainingAssetFiles.CreateOnce(TrainingAssetFiles.Authoring + "/Drawing.asset", () =>
            {
                var value = ScriptableObject.CreateInstance<DrawingProfile>(); TrainingAuthoring.Reference(value, "trajectory", geometry); return value;
            });
            var ice = TrainingAuthoring.Material("IceIndicator_NoVFX", new Color(0.35f, 0.8f, 1), true);
            var visual = TrainingAuthoring.Prefab(TrainingAssetFiles.Prefabs + "/IceIndicator.prefab", () =>
            {
                var root = TrainingAuthoring.Node("IceIndicator_NoVFX", null, Vector3.zero);
                TrainingAuthoring.Primitive("VisibleSphere", root.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.24f, ice, false);
                root.SetActive(false); return root;
            });
            var ability = TrainingAssetFiles.CreateOnce(TrainingAssetFiles.Authoring + "/IceAbility.asset", () =>
            {
                var value = ScriptableObject.CreateInstance<ProjectileAbilityDefinition>(); TrainingAuthoring.Reference(value, "visualPrefab", visual); return value;
            });
            var clips = Clips();
            var clear = TrainingAuthoring.Material("ClearTrajectory", new Color(0.1f, 1, 0.75f), true);
            var blocked = TrainingAuthoring.Material("BlockedTrajectory", new Color(1, 0.2f, 0.1f), true);
            var player = TrainingAuthoring.Prefab(TrainingAssetFiles.Prefabs + "/Player.prefab",
                () => Player(movement, melee, dodge, ability, drawing, clips, clear, blocked, false));
            var alternate = TrainingAuthoring.Prefab(TrainingAssetFiles.Prefabs + "/PlayerAlternate.prefab",
                () => Player(movement, melee, shortDodge, ability, drawing, clips, clear, blocked, true));
            var wood = TrainingAuthoring.Material("DummyWood", new Color(0.45f, 0.25f, 0.1f));
            var paleWood = TrainingAuthoring.Material("PaleWood", new Color(0.72f, 0.52f, 0.27f));
            var dummy = TrainingAuthoring.Prefab(TrainingAssetFiles.Prefabs + "/Dummy.prefab", () => Dummy(wood, paleWood));
            var area = TrainingAuthoring.Prefab(TrainingAssetFiles.Prefabs + "/MeadowArea.prefab", () => Area(wood, paleWood));
            var definition = Definition("MeadowTraining", area, player, dummy);
            Definition("MeadowTrainingAlternate", area, alternate, dummy);
            TrainingInputBuilder.Build(); definition.Validate(); AssetDatabase.SaveAssets(); return definition;
        }

        private static TrainingDefinition Definition(string name, GameObject area, GameObject player, GameObject dummy)
        {
            return TrainingAssetFiles.CreateOnce(TrainingAssetFiles.Authoring + "/" + name + ".asset", () =>
            {
                var definition = ScriptableObject.CreateInstance<TrainingDefinition>();
                TrainingAuthoring.Reference(definition, "areaPrefab", area.GetComponent<TrainingAreaView>());
                TrainingAuthoring.Reference(definition, "playerPrefab", player.GetComponent<GameplayActor>());
                TrainingAuthoring.Reference(definition, "dummyPrefab", dummy.GetComponent<TrainingDummy>()); return definition;
            });
        }

        private static CharacterClipSet Clips()
        {
            var source = AssetDatabase.LoadAllAssetsAtPath(TrainingAssetFiles.ModelPath).OfType<AnimationClip>().ToArray();
            return TrainingAssetFiles.CreateOnce(TrainingAssetFiles.Authoring + "/CharacterClips.asset", () =>
            {
                var clips = ScriptableObject.CreateInstance<CharacterClipSet>();
                foreach (string field in new[] { "idle", "walk", "run", "jump", "melee", "cast" })
                {
                    string original = field == "melee" || field == "cast" ? "Attack" : char.ToUpperInvariant(field[0]) + field.Substring(1);
                    var clip = source.Single(value => value.name == original);
                    if (field == "jump" || field == "melee" || field == "cast")
                    {
                        var template = clip;
                        clip = TrainingAssetFiles.CreateOnce(TrainingAssetFiles.Authoring + "/Clips/" + field + ".anim", () =>
                        {
                            var copy = UnityEngine.Object.Instantiate(template); copy.name = field;
                            var settings = AnimationUtility.GetAnimationClipSettings(copy); settings.loopTime = false;
                            AnimationUtility.SetAnimationClipSettings(copy, settings); return copy;
                        });
                    }
                    TrainingAuthoring.Reference(clips, field, clip);
                }
                clips.Validate(); return clips;
            });
        }

        private static GameObject Player(CharacterMovementProfile movement, MeleeDefinition melee, DodgeDefinition dodge, ProjectileAbilityDefinition ability,
            DrawingProfile drawing, CharacterClipSet clips, Material clear, Material blocked, bool alternate)
        {
            var root = TrainingAuthoring.Node(alternate ? "PlayerAlternate" : "Player", null, Vector3.zero); root.tag = "Player";
            var capsule = root.AddComponent<CharacterController>(); capsule.height = 1.85f; capsule.radius = 0.35f;
            capsule.center = Vector3.up * 0.925f; capsule.stepOffset = 0.3f; capsule.skinWidth = 0.04f; capsule.minMoveDistance = 0;
            var motor = root.AddComponent<CharacterMotor>(); TrainingAuthoring.Reference(motor, "controller", capsule);
            var imported = AssetDatabase.LoadAssetAtPath<GameObject>(TrainingAssetFiles.ModelPath);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(imported); model.transform.SetParent(root.transform, false);
            var animators = model.GetComponentsInChildren<Animator>(true);
            if (animators.Length != 1) throw new InvalidOperationException("Expected one imported Animator root.");
            var socket = TrainingAuthoring.Node("CastingSocket", root.transform, new Vector3(0.35f, 1.25f, 0.45f)).transform;
            var meleeOrigin = TrainingAuthoring.Node("MeleeOrigin", root.transform, new Vector3(0, 1.05f, 0.25f)).transform;
            var camera = TrainingAuthoring.Node("CameraAnchor", root.transform, Vector3.up * 1.45f).transform;
            var presentation = root.AddComponent<CharacterPresentation>();
            TrainingAuthoring.Reference(presentation, "animator", animators[0]); TrainingAuthoring.Reference(presentation, "clips", clips);
            TrainingAuthoring.Reference(presentation, "castingSocket", socket);
            if (alternate)
                TrainingAuthoring.Primitive("AlternatePresentationMarker", root.transform, PrimitiveType.Sphere,
                    new Vector3(0.5f, 1.4f, 0), Vector3.one * 0.2f, TrainingAuthoring.Material("AlternateGold", new Color(1, 0.65f, 0.1f)), false);
            var interaction = root.AddComponent<DrawnAbilityInteraction>();
            TrainingAuthoring.Reference(interaction, "profile", drawing);
            TrainingAuthoring.Reference(interaction, "clearLine", Line(root.transform, "ClearPreview", clear));
            TrainingAuthoring.Reference(interaction, "blockedLine", Line(root.transform, "BlockedPreview", blocked));
            var actor = root.AddComponent<GameplayActor>();
            TrainingAuthoring.Reference(actor, "movement", movement); TrainingAuthoring.Reference(actor, "melee", melee);
            TrainingAuthoring.Reference(actor, "dodge", dodge);
            TrainingAuthoring.Reference(actor, "projectile", ability); TrainingAuthoring.Reference(actor, "motor", motor);
            TrainingAuthoring.Reference(actor, "presentation", presentation); TrainingAuthoring.Reference(actor, "interaction", interaction);
            TrainingAuthoring.Reference(actor, "meleeOrigin", meleeOrigin); TrainingAuthoring.Reference(actor, "cameraAnchor", camera);
            actor.ValidateAuthoring(); return root;
        }

        private static LineRenderer Line(Transform root, string name, Material material)
        {
            var line = TrainingAuthoring.Node(name, root, Vector3.zero).AddComponent<LineRenderer>();
            line.sharedMaterial = material; line.useWorldSpace = true; line.widthMultiplier = 0.035f;
            line.positionCount = 0; line.enabled = false; return line;
        }

        private static GameObject Dummy(Material wood, Material pale)
        {
            var root = TrainingAuthoring.Node("PracticeDummy", null, Vector3.zero);
            var health = root.AddComponent<HealthReceiver>();
            var dummy = root.AddComponent<TrainingDummy>(); TrainingAuthoring.Reference(dummy, "health", health);
            var body = TrainingAuthoring.Primitive("Body", root.transform, PrimitiveType.Capsule, Vector3.up * 0.95f, new Vector3(0.55f, 0.95f, 0.55f), wood, true);
            body.AddComponent<Hurtbox>().Bind(health);
            var head = TrainingAuthoring.Primitive("Head", root.transform, PrimitiveType.Sphere, Vector3.up * 1.9f, Vector3.one * 0.42f, pale, true);
            head.AddComponent<Hurtbox>().Bind(health);
            TrainingAuthoring.Primitive("Arms", root.transform, PrimitiveType.Cube, Vector3.up * 1.2f, new Vector3(1.2f, 0.15f, 0.2f), wood, false);
            TrainingAuthoring.Primitive("Stand", root.transform, PrimitiveType.Cylinder, Vector3.up * 0.08f, new Vector3(0.7f, 0.08f, 0.7f), wood, false);
            return root;
        }

        private static GameObject Area(Material wood, Material pale)
        {
            var root = TrainingAuthoring.Node("MeadowTrainingArea", null, Vector3.zero);
            var area = root.AddComponent<TrainingAreaView>();
            TrainingAuthoring.Reference(area, "playerSpawn", TrainingAuthoring.Node("PlayerSpawn", root.transform, new Vector3(0, 0.34f, -20)).transform);
            TrainingAuthoring.Reference(area, "dummySpawn", TrainingAuthoring.Node("DummySpawn", root.transform, new Vector3(0, 0, 10)).transform);
            TrainingAuthoring.Reference(area, "actors", TrainingAuthoring.Node("SessionActors", root.transform, Vector3.zero).transform);
            TrainingAuthoring.Reference(area, "projectiles", TrainingAuthoring.Node("Projectiles", root.transform, Vector3.zero).transform);
            var staging = TrainingAuthoring.Node("InactiveStaging", root.transform, Vector3.zero); staging.SetActive(false);
            TrainingAuthoring.Reference(area, "inactiveStaging", staging.transform);
            var house = TrainingAuthoring.Node("HousePlaceholder", root.transform, Vector3.zero).transform;
            Box(house, "Floor", new Vector3(0, 0.15f, -20), new Vector3(8, 0.3f, 10), pale);
            Box(house, "Back", new Vector3(0, 1.7f, -25), new Vector3(8, 3.4f, 0.2f), wood);
            Box(house, "Left", new Vector3(-4, 1.7f, -20), new Vector3(0.2f, 3.4f, 10), wood);
            Box(house, "Right", new Vector3(4, 1.7f, -20), new Vector3(0.2f, 3.4f, 10), wood);
            Box(house, "DoorLeft", new Vector3(-2.6f, 1.7f, -15), new Vector3(2.8f, 3.4f, 0.2f), wood);
            Box(house, "DoorRight", new Vector3(2.6f, 1.7f, -15), new Vector3(2.8f, 3.4f, 0.2f), wood);
            Box(house, "DoorHeader", new Vector3(0, 2.9f, -15), new Vector3(2.4f, 1, 0.2f), wood);
            Box(house, "Roof", new Vector3(0, 3.5f, -20), new Vector3(8.4f, 0.2f, 10.4f), pale);
            Box(root.transform, "PracticeObstruction", new Vector3(3, 1.5f, 5), new Vector3(2, 3, 0.2f), wood);
            area.Validate(); root.SetActive(false); return root;
        }
        private static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material) =>
            TrainingAuthoring.Primitive(name, parent, PrimitiveType.Cube, position, size, material, true);
    }
}
