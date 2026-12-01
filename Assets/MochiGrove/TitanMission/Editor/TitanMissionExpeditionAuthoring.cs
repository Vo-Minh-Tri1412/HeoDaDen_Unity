using System;
using System.IO;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Integration;
using MochiGrove.TitanMission.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        public static void UpgradeExpedition()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit PlayMode before mission authoring.");
            var open = SceneManager.GetSceneByPath(ScenePath);
            if (open.isLoaded && open.isDirty) throw new InvalidOperationException("Save the mission scene before upgrading.");
            var scene = open.isLoaded ? open : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var host = scene.GetRootGameObjects().Select(node => node.GetComponent<TitanMissionHost>()).Single(node => node);
            if (WireExpedition(host) && !EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save The Blue expedition content.");
            AssetDatabase.SaveAssets();
        }

        private static bool WireExpedition(TitanMissionHost host)
        {
            var fields = new SerializedObject(host);
            if (fields.FindProperty("horse").objectReferenceValue) return false;
            var mission = (MissionTuning)fields.FindProperty("tuning").objectReferenceValue;
            var catalog = (FoundationCatalog)fields.FindProperty("playerCatalog").objectReferenceValue;
            var raw = Supply("mission.raw-meat", "Raw Meat", ItemKind.Material, 4, 0);
            var meal = Supply("mission.cooked-meat", "Cooked Meat", ItemKind.Food, 4, 32);
            var hide = Supply("mission.hide", "Beast Hide", ItemKind.Material, 5, 0);
            string catalogPath = Content + "/ExpeditionCatalog.asset";
            var local = AssetDatabase.LoadAssetAtPath<FoundationCatalog>(catalogPath);
            if (!local)
            {
                local = Object.Instantiate(catalog);
                Array(local, "items", catalog.Items.Concat(new[] { raw, meal, hide }).ToArray());
                AssetDatabase.CreateAsset(local, catalogPath);
            }
            var sample = AssetDatabase.LoadAssetAtPath<WildlifeDefinition>(Content + "/Forager.asset");
            if (!sample)
            {
                sample = ScriptableObject.CreateInstance<WildlifeDefinition>();
                sample.loot = new[] { new SupplyStack(raw.Id, 1), new SupplyStack(hide.Id, 1) };
                AssetDatabase.CreateAsset(sample, Content + "/Forager.asset");
            }
            var tuning = AssetDatabase.LoadAssetAtPath<ExpeditionTuning>(Content + "/ExpeditionTuning.asset");
            if (!tuning)
            {
                tuning = ScriptableObject.CreateInstance<ExpeditionTuning>();
                tuning.mountOrigin = Point(-24, 15);
                tuning.wildlife = new[]
                {
                    new WildlifeSpawn { id = "forager-snow-01", species = sample, origin = Point(-14, 22) },
                    new WildlifeSpawn { id = "forager-plain-01", species = sample, origin = Point(-15, 62) },
                    new WildlifeSpawn { id = "forager-plain-02", species = sample, origin = Point(15, 75) }
                };
                AssetDatabase.CreateAsset(tuning, Content + "/ExpeditionTuning.asset");
            }
            Set(mission, "expedition", tuning);
            Set(host, "playerCatalog", local);
            Set(host, "rawMeat", raw);
            Set(host, "cookedMeat", meal);
            Set(host, "hide", hide);
            var root = Node(host.transform, "Expedition", Vector3.zero);
            var animalMaterial = ColorAsset("Forager", new Color(.58f, .45f, .31f));
            var earMaterial = ColorAsset("Forager accents", new Color(.27f, .2f, .14f));
            var markerMaterial = ColorAsset("Loot marker", new Color(.77f, .62f, .18f));
            var animals = tuning.wildlife.Select(spawn => Forager(root, spawn, animalMaterial, earMaterial, markerMaterial)).ToArray();
            Set(host, "horse", Horse(root, tuning.mountOrigin, animalMaterial, earMaterial));
            Array(host, "wildlife", animals);
            return true;
        }

        private static WildlifeActor Forager(Transform parent, WildlifeSpawn spawn, Material coat, Material accents, Material shine)
        {
            var root = Node(parent, "Forager · " + spawn.id, spawn.origin);
            root.gameObject.layer = ActorLayer;
            var body = Node(root, "Visual", root.position);
            Shape(body, "Body", new Vector3(0, .33f, 0), new Vector3(.55f, .55f, .8f), coat);
            Shape(body, "Head", new Vector3(0, .53f, .34f), new Vector3(.44f, .42f, .4f), coat);
            Shape(body, "Left ear", new Vector3(-.12f, .86f, .37f), new Vector3(.12f, .52f, .14f), accents);
            Shape(body, "Right ear", new Vector3(.12f, .86f, .37f), new Vector3(.12f, .52f, .14f), accents);
            Shape(body, "Tail", new Vector3(0, .35f, -.41f), new Vector3(.26f, .25f, .25f), accents);
            var halo = Box(root, "Meat and Hide", root.position + Vector3.up * .92f, Vector3.one * .22f, shine, false);
            halo.transform.rotation = Quaternion.Euler(0, 45, 45);
            halo.SetActive(false);
            var collider = root.gameObject.AddComponent<BoxCollider>();
            collider.center = Vector3.up * .46f;
            collider.size = new Vector3(.64f, .92f, .95f);
            var actor = root.gameObject.AddComponent<WildlifeActor>();
            String(actor, "identity", spawn.id);
            Set(actor, "body", body);
            Set(actor, "lootMarker", halo);
            Set(actor, "hitbox", collider);
            root.gameObject.AddComponent<Hurtbox>().Bind(actor);
            return actor;
        }

        private static Transform Horse(Transform parent, Vector3 origin, Material coat, Material accents)
        {
            var root = Node(parent, "Horse · Saddlebags", origin);
            Shape(root, "Body", new Vector3(0, .89f, 0), new Vector3(.76f, .82f, 1.6f), coat);
            Shape(root, "Neck", new Vector3(0, 1.23f, .54f), new Vector3(.47f, .94f, .48f), coat);
            Shape(root, "Head", new Vector3(0, 1.6f, .85f), new Vector3(.38f, .44f, .63f), coat);
            Shape(root, "Mane", new Vector3(0, 1.43f, .32f), new Vector3(.21f, .68f, .32f), accents);
            Shape(root, "Left ear", new Vector3(-.13f, 1.88f, .72f), new Vector3(.12f, .38f, .13f), accents);
            Shape(root, "Right ear", new Vector3(.13f, 1.88f, .72f), new Vector3(.12f, .38f, .13f), accents);
            foreach (float x in new[] { -.26f, .26f })
                foreach (float z in new[] { -.49f, .49f })
                    Shape(root, "Leg", new Vector3(x, .37f, z), new Vector3(.18f, .74f, .21f), accents);
            Shape(root, "Tail", new Vector3(0, .68f, -.84f), new Vector3(.13f, .64f, .14f), accents);
            Box(root, "Saddlebag", origin + new Vector3(.39f, .93f, -.15f), new Vector3(.26f, .49f, .53f), accents, false);
            return root;
        }

        private static void Shape(Transform parent, string label, Vector3 local, Vector3 scale, Material material) =>
            Primitive(parent, label, PrimitiveType.Sphere, parent.position + local, scale, material, false);

        private static FoundationItem Supply(string id, string label, ItemKind kind, int stack, float hunger)
        {
            string path = Content + "/" + id + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<FoundationItem>(path);
            if (existing) return existing;
            var item = ScriptableObject.CreateInstance<FoundationItem>();
            Fields(item, properties =>
            {
                properties.FindProperty("id").stringValue = id;
                properties.FindProperty("displayName").stringValue = label;
                properties.FindProperty("description").stringValue = "Expedition supply from The Blue territory.";
                properties.FindProperty("kind").enumValueIndex = (int)kind;
                properties.FindProperty("stackLimit").intValue = stack;
                properties.FindProperty("hunger").floatValue = hunger;
            });
            AssetDatabase.CreateAsset(item, path);
            return item;
        }
    }
}
