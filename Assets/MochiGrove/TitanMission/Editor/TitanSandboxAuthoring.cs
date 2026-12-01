using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.NpcReaction.Runtime;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Integration;
using MochiGrove.TitanMission.Runtime;
using MochiGrove.World.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        private const string SandboxContent = Content + "/Sandbox";
        private const string SandboxScene = SandboxContent + "/TheBlueSandbox.unity";
        private const string ThermalAssets = "Assets/MochiGrove/Environment/Authoring/";
        private const string PlayerAudio = "Assets/MochiGrove/PlayerAudio/Clips/";

        [MenuItem("MochiGrove/The Blue/Open v004 Sandbox")]
        public static void OpenSandbox()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(SandboxScene);
        }

        public static void BuildSandboxWindows()
        {
            string output = System.Environment.GetEnvironmentVariable("MOCHI_TITAN_PLAYER_OUTPUT");
            if (string.IsNullOrWhiteSpace(output) || !Path.IsPathRooted(output))
                throw new InvalidOperationException("Set an absolute MOCHI_TITAN_PLAYER_OUTPUT.");
            WorldPlayerBuild.BuildScene(output, SandboxScene, "HeoDaDenTheBlueSandbox.exe");
        }

        public static void AddSandboxProof()
        {
            var scene = EditorSceneManager.OpenScene(SandboxScene, OpenSceneMode.Single);
            var host = scene.GetRootGameObjects().Select(root => root.GetComponent<TitanMissionHost>()).Single(value => value);
            if (!host.GetComponent<TitanSandboxProof>()) Set(host.gameObject.AddComponent<TitanSandboxProof>(), "host", host);
            if (!host.transform.Find("Ridge boulder"))
            {
                var world = scene.GetRootGameObjects().Select(root => root.GetComponent<MochiGrove.World.Runtime.WorldStreamer>()).Single(value => value);
                var rockGround = GroundAt(world.Definition, new Vector2(2070.1f, 4753));
                var rock = Primitive(host.transform, "Ridge boulder", PrimitiveType.Sphere, rockGround + Vector3.up * .68f,
                    new Vector3(4.5f, 4.1f, 3.9f), Required<Material>(Content + "/Blocker.mat"), true);
                rock.transform.rotation = Quaternion.Euler(12, 25, -11);
            }
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save sandbox proof fixture.");
        }

        public static void CreateSandbox()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(SandboxScene))
                throw new InvalidOperationException("Exit Play Mode and preserve an existing sandbox scene.");
            if (!AssetDatabase.IsValidFolder(SandboxContent)) AssetDatabase.CreateFolder(Content, "Sandbox");
            if (!AssetDatabase.CopyAsset(RouteScene, SandboxScene)) throw new IOException("Cannot copy the v004 route.");
            var scene = EditorSceneManager.OpenScene(SandboxScene, OpenSceneMode.Single);
            var host = scene.GetRootGameObjects().Select(n => n.GetComponent<TitanMissionHost>()).Single(n => n);
            var fields = new SerializedObject(host);
            var tuning = Object.Instantiate((MissionTuning)fields.FindProperty("tuning").objectReferenceValue);
            tuning.sandbox = true;
            tuning.eggSlots = System.Array.Empty<Vector3>();
            tuning.lureRange = 70;
            tuning.safeDistance = 7;
            AssetDatabase.CreateAsset(tuning, SandboxContent + "/Tuning.asset");
            Set(host, "tuning", tuning);
            var catalog = Object.Instantiate((FoundationCatalog)fields.FindProperty("playerCatalog").objectReferenceValue);
            var raw = (FoundationItem)fields.FindProperty("rawMeat").objectReferenceValue;
            var lure = ScriptableObject.CreateInstance<FoundationItem>();
            String(lure, "id", "sandbox.lure-egg");
            String(lure, "displayName", "Lure Egg");
            String(lure, "description", "Drop on dry ground with G. Pick up with E before it is eaten.");
            Fields(lure, s => s.FindProperty("stackLimit").intValue = 4);
            AssetDatabase.CreateAsset(lure, SandboxContent + "/LureEgg.asset");
            Array(catalog, "items", catalog.Items.Append(lure).ToArray());
            Fields(catalog, s =>
            {
                var seed = s.FindProperty("starterInventory");
                foreach (var item in new[] { (lure, 3), (raw, 2) })
                {
                    var element = seed.GetArrayElementAtIndex(seed.arraySize++);
                    element.FindPropertyRelative("id").stringValue = item.Item1.Id;
                    element.FindPropertyRelative("quantity").intValue = item.Item2;
                }
            });
            AssetDatabase.CreateAsset(catalog, SandboxContent + "/Catalog.asset");
            Set(host, "playerCatalog", catalog);
            var sites = host.GetComponentsInChildren<MissionSite>(true);
            foreach (var site in sites)
                if (site.Kind is MissionSiteKind.Egg or MissionSiteKind.Camp) Object.DestroyImmediate(site.gameObject);
            Array(host, "sites", sites.Where(s => s).ToArray());
            Object.DestroyImmediate(host.GetComponent<TitanV004Verification>());
            Object.DestroyImmediate(host.GetComponent<MissionOverlay>());

            var sandbox = host.gameObject.AddComponent<TitanSandbox>();
            Set(host, "sandbox", sandbox);
            Set(host.gameObject.AddComponent<TitanSandboxHud>(), "host", host);
            var environment = host.gameObject.AddComponent<EnvironmentWorldHost>();
            Set(sandbox, "environment", environment);
            Set(environment, "simulationProfile", Required<EnvironmentalSimulationProfile>(ThermalAssets + "Simulation.asset"));
            Set(environment, "terrainMapping", Required<TerrainMaterialBinding>(ThermalAssets + "TerrainPhysicalMapping.asset"));
            var cold = Required<ThermalSourceProfile>(ThermalAssets + "Sources/DrawnCold.asset");
            Fields(environment, serialized =>
            {
                var mappings = serialized.FindProperty("projectileInfluences");
                var iceSpells = new[] { "ice-drawn-v1", "ice-drawn-focused-v1" };
                mappings.arraySize = iceSpells.Length;
                for (int i = 0; i < iceSpells.Length; i++)
                {
                    var mapping = mappings.GetArrayElementAtIndex(i);
                    mapping.FindPropertyRelative("abilityId").stringValue = iceSpells[i];
                    mapping.FindPropertyRelative("source").objectReferenceValue = cold;
                }
            });
            Mask(environment, "occlusionMask", 1 << BlockerLayer);
            var heat = Object.Instantiate(Required<ThermalSourceProfile>(ThermalAssets + "Sources/HeatDevice.asset"));
            Fields(heat, s =>
            {
                s.FindProperty("influenceRadius").floatValue = 2.2f;
                s.FindProperty("wattsPerCubicMetre").doubleValue = 175000;
            });
            AssetDatabase.CreateAsset(heat, SandboxContent + "/FireHeat.asset");
            Set(sandbox, "heat", heat);
            Set(sandbox, "lureEgg", lure);

            var colour = SandboxMaterial("Egg", new Color(.94f, .79f, .46f));
            var meat = SandboxMaterial("Food", new Color(.76f, .12f, .22f));
            var fire = SandboxMaterial("Embers", new Color(1, .22f, .045f), new Color(2.6f, .46f, .035f));
            var ash = SandboxMaterial("Ash", new Color(.12f, .09f, .10f));
            var flare = SandboxMaterial("Flame tip", new Color(1, .64f, .16f), new Color(3.2f, 1.4f, .14f));
            var orbMaterial = SandboxMaterial("Orb", new Color(.20f, .66f, .81f), new Color(.22f, 1.1f, 1.7f));
            var eggObject = (GameObject)fields.FindProperty("egg").objectReferenceValue;
            eggObject.GetComponent<Renderer>().sharedMaterial = colour;
            eggObject.transform.localScale = new Vector3(.34f, .48f, .34f);
            var fireRoot = Node(host.transform, "Heat source presentation", Vector3.zero);
            Set(sandbox, "fireView", fireRoot);
            SandboxShape(fireRoot, "Charcoal", PrimitiveType.Sphere, Vector3.down * .10f, new Vector3(.72f,.16f,.62f), ash);
            SandboxShape(fireRoot, "Flame", PrimitiveType.Sphere, Vector3.up * .15f, new Vector3(.27f,.64f,.29f), fire);
            SandboxShape(fireRoot, "Flame core", PrimitiveType.Sphere, new Vector3(-.1f,.39f,0), new Vector3(.13f,.44f,.14f), flare);
            var glow = fireRoot.gameObject.AddComponent<Light>();
            glow.type = LightType.Point; glow.color = new Color(1, .46f, .18f); glow.range = 7; glow.intensity = 3.4f;
            fireRoot.gameObject.SetActive(false);

            var surface = Required<EnvironmentalMaterialDefinition>(ThermalAssets + "Materials/TestBody.asset");
            if (!AssetDatabase.LoadAssetAtPath<EnvironmentBody>(SandboxContent + "/Cookable.prefab"))
                ThermalProxy("Cookable", surface, meat, new Vector3(.34f,.19f,.27f), 10);
            Set(sandbox, "warmthPrefab", ThermalProxy("Warmth", surface, null, new Vector3(.32f,.44f,.32f), 15));
            ConfigureSystemicProps(sandbox);
            Set(sandbox, "riverSupply", Required<RiverSupplyDefinition>(SandboxContent + "/RiverSupply.asset"));
            Array(sandbox, "recipes", new[]
            {
                Required<SandboxThermalRecipe>(SandboxContent + "/CookMeat.asset"),
                Required<SandboxThermalRecipe>(SandboxContent + "/BoilWater.asset")
            });
            var orb = host.gameObject.AddComponent<TitanScoutOrb>();
            var orbView = SandboxShape(host.transform, "Scout orb", PrimitiveType.Sphere, Vector3.zero, Vector3.one * .28f, orbMaterial);
            orbView.layer = ActorLayer;
            orbView.SetActive(false);
            Set(orb, "orbView", orbView.transform);
            Set(sandbox, "orb", orb);
            Set(sandbox, "worldAudio", SandboxAudio(host.transform, "World cues", 1));
            Set(sandbox, "eggCue", AssetDatabase.LoadAssetAtPath<AudioClip>(PlayerAudio + "equip.wav"));
            Set(orb, "audioSource", SandboxAudio(host.transform, "Scout cues", 0));
            Set(orb, "enterCue", AssetDatabase.LoadAssetAtPath<AudioClip>(PlayerAudio + "menu-open.wav"));
            Set(orb, "exitCue", AssetDatabase.LoadAssetAtPath<AudioClip>(PlayerAudio + "menu-close.wav"));
            WireSandboxActors(host, orb, tuning);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save sandbox scene.");
        }

        private static void WireSandboxActors(TitanMissionHost host, TitanScoutOrb orb, MissionTuning tuning)
        {
            var knight = Required<GameObject>("Assets/MochiGrove/Training/Art/Knight/knight.glb");
            var guard = SandboxMaterial("Guard armour", new Color(.56f, .18f, .077f));
            var witness = SandboxMaterial("Traveller clothes", new Color(.14f, .39f, .28f));
            var watching = new List<ReactionTarget>();
            foreach (var actor in host.GetComponentsInChildren<MissionWitnessView>(true))
            {
                var route = System.Array.Find(tuning.witnesses, w => w.id == actor.Identity);
                var original = actor.GetComponent<Renderer>();
                if (original) Object.DestroyImmediate(original);
                var node = Node(actor.transform, "Humanoid placeholder", actor.transform.position - Vector3.up * .86f);
                node.localScale = new Vector3(1 / actor.transform.localScale.x, 1 / actor.transform.localScale.y, 1 / actor.transform.localScale.z);
                var humanoid = (GameObject)PrefabUtility.InstantiatePrefab(knight, node);
                humanoid.transform.localPosition = Vector3.zero;
                humanoid.transform.localRotation = Quaternion.identity;
                var meshes = humanoid.GetComponentsInChildren<Renderer>(true);
                if (meshes.Length == 0) throw new InvalidDataException("Knight imported without a visible rig.");
                var bounds = meshes[0].bounds;
                foreach (var mesh in meshes)
                {
                    bounds.Encapsulate(mesh.bounds);
                    var materials = mesh.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++) materials[i] = route.Military ? guard : witness;
                    mesh.sharedMaterials = materials;
                }
                if (bounds.size.y < .01f) throw new InvalidDataException("Knight has no usable height.");
                humanoid.transform.localScale *= 1.77f / bounds.size.y;
                var fitted = meshes[0].bounds;
                foreach (var mesh in meshes) fitted.Encapsulate(mesh.bounds);
                humanoid.transform.position += Vector3.up * (node.position.y - fitted.min.y);
                if (route.Military) watching.Add(ReactionTarget(actor.transform, route.id + "-scout", .68f, .12f));
            }
            Array(orb, "watchTargets", watching.ToArray());

            var titan = host.GetComponentInChildren<TitanLure>(true).transform;
            var originalBody = titan.GetChild(0).GetComponent<Renderer>();
            if (originalBody) originalBody.enabled = false;
            var fur = SandboxMaterial("Titan hide", new Color(.14f, .37f, .54f));
            var chest = SandboxMaterial("Titan chest", new Color(.30f, .59f, .68f));
            var dark = SandboxMaterial("Titan horn", new Color(.064f, .143f, .23f));
            var eye = SandboxMaterial("Titan eyes", new Color(.61f, .92f, .91f), new Color(.18f, .8f, .84f));
            SandboxShape(titan, "Body", PrimitiveType.Sphere, new Vector3(0,3.65f,0), new Vector3(4.2f,4.4f,2.7f), fur);
            SandboxShape(titan, "Chest", PrimitiveType.Sphere, new Vector3(0,3.6f,.87f), new Vector3(3.2f,3.4f,1.55f), chest);
            SandboxShape(titan, "Head", PrimitiveType.Sphere, new Vector3(0,6.5f,.64f), new Vector3(2.8f,2.4f,2.4f), fur);
            SandboxShape(titan, "Muzzle", PrimitiveType.Sphere, new Vector3(0,6.12f,1.63f), new Vector3(1.65f,1.08f,1.02f), chest);
            foreach (float side in new[] { -1f, 1f })
            {
                SandboxShape(titan, "Eye", PrimitiveType.Sphere, new Vector3(side*.63f,6.72f,1.67f), new Vector3(.33f,.28f,.23f), eye);
                SandboxShape(titan, "Horn", PrimitiveType.Sphere, new Vector3(side*.88f,7.43f,.39f), new Vector3(.57f,1.17f,.60f), dark);
                SandboxShape(titan, "Arm", PrimitiveType.Capsule, new Vector3(side*2.1f,3.35f,.19f), new Vector3(1.45f,1.78f,1.61f), fur);
                SandboxShape(titan, "Leg", PrimitiveType.Capsule, new Vector3(side*1.07f,1.05f,.17f), new Vector3(1.58f,1.02f,1.63f), fur);
            }
        }

        private static void ConfigureSystemicProps(TitanSandbox sandbox)
        {
            const string cargoId = "e76881f014da443f9eb8e8a11d4656cc";
            var infused = Required<GameObject>(SandboxContent + "/InfusedCrate.prefab").GetComponent<MovableWorldObject>();
            var supply = Required<GameObject>(SandboxContent + "/SupplyCrate.prefab").GetComponent<MovableWorldObject>();
            var ice = Required<GameObject>(SandboxContent + "/PlayableIceTile.prefab").GetComponent<ThermalSupportTile>();
            var pad = Required<GameObject>(SandboxContent + "/CargoReceivingMarker.prefab").transform;
            if (!infused || !supply || !ice) throw new InvalidOperationException("The systemic sandbox prefabs lack their gameplay components.");
            Fields(sandbox, data =>
            {
                var list = data.FindProperty("movableProps");
                list.arraySize = 2;
                WritePlacement(list.GetArrayElementAtIndex(0), cargoId, infused, new Vector3(4.2f, 0, -.7f));
                WritePlacement(list.GetArrayElementAtIndex(1), "c343ff7d8e7f4ebb81d91f6f8a5af7f1", supply, new Vector3(7.6f, 0, 3.5f));
                data.FindProperty("iceTilePrefab").objectReferenceValue = ice;
                data.FindProperty("demonstrationCargo").stringValue = cargoId;
                data.FindProperty("deliveryMarkerPrefab").objectReferenceValue = pad;
                data.FindProperty("deliveryOffset").vector3Value = new Vector3(7.8f, 0, -.7f);
            });
        }

        private static void WritePlacement(SerializedProperty row, string id, MovableWorldObject prefab, Vector3 offset)
        {
            row.FindPropertyRelative("id").stringValue = id;
            row.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            row.FindPropertyRelative("offset").vector3Value = offset;
        }

        private static EnvironmentBody ThermalProxy(string name, EnvironmentalMaterialDefinition material, Material visual,
            Vector3 size, double initialCelsius)
        {
            var go = new GameObject(name);
            go.layer = ActorLayer;
            var body = go.AddComponent<EnvironmentBody>();
            var collision = go.AddComponent<BoxCollider>();
            collision.isTrigger = true;
            collision.size = size;
            Set(body, "material", material);
            Set(body, "geometry", collision);
            String(body, "localBodyGuid", Guid.NewGuid().ToString("D"));
            Fields(body, s => s.FindProperty("initialCelsius").doubleValue = initialCelsius);
            if (visual) SandboxShape(go.transform, "Food skin", PrimitiveType.Sphere, Vector3.zero, size, visual);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, SandboxContent + "/" + name + ".prefab");
            Object.DestroyImmediate(go);
            return prefab.GetComponent<EnvironmentBody>();
        }

        private static Material SandboxMaterial(string name, Color color, Color emission = default)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
            if (emission.maxColorComponent > 0)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission);
            }
            AssetDatabase.CreateAsset(material, SandboxContent + "/" + name + ".mat");
            return material;
        }

        private static GameObject SandboxShape(Transform parent, string name, PrimitiveType type, Vector3 offset,
            Vector3 size, Material material)
        {
            var shape = Primitive(parent, name, type, parent.position + offset, size, material, false);
            shape.layer = ActorLayer;
            return shape;
        }

        private static AudioSource SandboxAudio(Transform root, string name, float spatial)
        {
            var audio = Node(root, name, root.position).gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = spatial;
            audio.minDistance = 3;
            audio.maxDistance = 18;
            return audio;
        }
    }
}
