using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Actor;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.View;
using MochiGrove.NpcReaction.Runtime;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Integration;
using MochiGrove.TitanMission.Runtime;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        private const string Root = "Assets/MochiGrove/TitanMission";
        private const string Content = Root + "/Content";
        private const string Foundation = "Assets/MochiGrove/PlayerFoundation";
        private const string ScenePath = Content + "/TheBlue.unity";
        private const int BlockerLayer = 0;
        private const int ActorLayer = 2;

        public static void Open() => EditorSceneManager.OpenScene(ScenePath);

        public static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(ScenePath))
                throw new InvalidOperationException("Close PlayMode and preserve the existing The Blue scene.");
            if (!AssetDatabase.IsValidFolder(Content)) AssetDatabase.CreateFolder(Root, "Content");
            if (!AssetDatabase.CopyAsset(Foundation + "/Scenes/PlayerFoundation.unity", ScenePath))
                throw new IOException("Failed to copy camera template.");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var oldHost = roots.Select(go => go.GetComponent<PlayerFoundationHost>()).Single(value => value);
            var view = oldHost.GetComponent<ThirdPersonView>();
            var rig = oldHost.gameObject;
            var oldFields = new SerializedObject(oldHost);
            Object player = oldFields.FindProperty("playerPrefab").objectReferenceValue;
            Object bindings = oldFields.FindProperty("gameplayBindings").objectReferenceValue;
            Object catalog = oldFields.FindProperty("catalog").objectReferenceValue;

            foreach (var root in roots) if (root != rig) Object.DestroyImmediate(root);
            foreach (var behaviour in rig.GetComponents<MonoBehaviour>())
                if (behaviour != view) Object.DestroyImmediate(behaviour);
            var protectedNames = new HashSet<string> { "Main Camera", "FreeCamera", "AimCamera", "CameraPivot" };
            foreach (var child in rig.transform.Cast<Transform>().ToArray())
                if (!protectedNames.Contains(child.name)) Object.DestroyImmediate(child.gameObject);
            rig.name = "Mission Camera";

            var illumination = new GameObject("Greybox Sun").AddComponent<Light>();
            illumination.type = LightType.Directional;
            illumination.intensity = 1.2f;
            illumination.shadows = LightShadows.Soft;
            illumination.transform.rotation = Quaternion.Euler(45, -25, 0);

            var rootNode = new GameObject("The Blue Mission");
            var layout = rootNode.transform;
            var host = rootNode.AddComponent<TitanMissionHost>();
            Set(rootNode.AddComponent<MissionOverlay>(), "host", host);
            Set(rootNode.AddComponent<MissionVerification>(), "host", host);

            var tuning = AssetDatabase.LoadAssetAtPath<MissionTuning>(Content + "/MissionTuning.asset");
            if (!tuning)
            {
                tuning = ScriptableObject.CreateInstance<MissionTuning>();
                tuning.eggSlots = new[] { Point(2, 26), Point(-2, 47), Point(2, 70), Point(-2, 94), Point(2, 114), Point(0, 130) };
                tuning.witnesses = Routes();
                AssetDatabase.CreateAsset(tuning, Content + "/MissionTuning.asset");
            }

            var ground = ColorAsset("Floor", new Color(.31f, .37f, .36f));
            var snow = ColorAsset("Snow", new Color(.68f, .77f, .78f));
            var rock = ColorAsset("Blocker", new Color(.37f, .4f, .45f));
            var neutral = ColorAsset("Station", new Color(.38f, .51f, .7f));
            var orange = ColorAsset("Guard", new Color(.73f, .31f, .15f));
            var citizen = ColorAsset("Witness", new Color(.45f, .73f, .28f));
            var blue = ColorAsset("Blue", new Color(.13f, .55f, .77f));
            var ice = ColorAsset("Ice", new Color(.35f, .86f, .88f));

            Box(layout, "Hub · west of Ring 2", new Vector3(0, -.6f, -20), new Vector3(92, 1, 44), ground);
            Box(layout, "Snow route", new Vector3(0, -.5f, 25), new Vector3(92, 1, 50), snow);
            Box(layout, "Central Plains", new Vector3(0, -.5f, 101.5f), new Vector3(92, 1, 93), ground);
            Box(layout, "Side ford for Tuxedo", new Vector3(-28, -.5f, 52.5f), new Vector3(36, 1, 5), ground);
            Box(layout, "River", new Vector3(17, -1.2f, 52.5f), new Vector3(58, .3f, 5), blue, false);
            var bridge = Box(layout, "Ice bridge (field)", new Vector3(0, -.15f, 52.5f), new Vector3(9, .3f, 5.5f), ice);
            bridge.SetActive(false);
            Box(layout, "Screen · short", new Vector3(-4.5f, .95f, 32), new Vector3(3, 1.9f, 6), rock);
            Box(layout, "Screen · tall", new Vector3(13, 3.5f, 62), new Vector3(3, 7, 15), rock);
            Box(layout, "Outer wall west", new Vector3(-13, 3.5f, 138), new Vector3(18, 7, 3), rock);
            Box(layout, "Outer wall east", new Vector3(13, 3.5f, 138), new Vector3(18, 7, 3), rock);
            Box(layout, "Defense markers", new Vector3(-6, .3f, 126), new Vector3(1.2f, .6f, 1.2f), orange, false);

            var hub = Node(layout, "Hub spawn", Point(0, -35) + Vector3.up * .15f);
            var field = Node(layout, "Field spawn", Point(-6, 16) + Vector3.up * .1f);
            var projectileRoot = Node(layout, "Projectiles", Vector3.zero);
            var staging = Node(layout, "Staging", Vector3.zero);
            staging.gameObject.SetActive(false);
            var riverPass = Node(layout, "River boundary", Point(0, 49));
            var wallBoundary = Node(layout, "Wall public sight region", Point(0, 125));

            var titanRoot = Node(layout, "The Blue", Point(0, 8));
            var titanBody = Primitive(titanRoot, "The Blue body", PrimitiveType.Capsule, titanRoot.position + Vector3.up * 4,
                new Vector3(4.2f, 4, 4.2f), blue, true);
            titanBody.layer = ActorLayer;
            Target(titanBody, MissionCombatRole.Titan);
            var titanTarget = ReactionTarget(titanRoot, "the-blue", 5.4f, 2.6f);
            var lure = titanRoot.gameObject.AddComponent<TitanLure>();
            Set(lure, "riverPass", riverPass);
            Set(lure, "wallBoundary", wallBoundary);
            Mask(lure, "blockers", 1 << BlockerLayer);

            var duel = Primitive(layout, "Tabby · opponent", PrimitiveType.Capsule, Point(3, -25) + Vector3.up,
                new Vector3(.85f, 1, .85f), orange, true);
            duel.layer = ActorLayer;
            Target(duel, MissionCombatRole.Tabby);
            var egg = Primitive(layout, "Hidden egg", PrimitiveType.Sphere, Vector3.zero, new Vector3(.42f, .54f, .42f), ice, false);
            var beacon = Primitive(layout, "Scout trial beacon", PrimitiveType.Sphere, Point(0, -13) + Vector3.up,
                Vector3.one * .7f, ice, false);
            var trial = ReactionTarget(beacon.transform, "trial-beacon", 0);

            var sites = new List<MissionSite>
            {
                Site(layout, MissionSiteKind.Market, Point(-8, -30), neutral, "Lakeside Market", "1 warm, 2 cook & eat, 3 freeze water."),
                Site(layout, MissionSiteKind.Neon, Point(-8, -21), neutral, "Neon Street", "3 test shadow veil. Concealing traces costs MP."),
                Site(layout, MissionSiteKind.Library, Point(8, -21), neutral, "Library", "The Magic Village pledged to stop Titans reaching the plains in exchange for aid."),
                Site(layout, MissionSiteKind.ScheduleBoard, Point(8, -16), neutral, "Patrol Schedule", "Collect witness and guard schedules to read with M."),
                Site(layout, MissionSiteKind.Tabby, Point(0, -23), orange, "Tabby", "I'm looking for someone who knows the route. Complete the three stations first."),
                Site(layout, MissionSiteKind.Briefing, Point(0, -7), neutral, "Briefing Table", "Read the objective, trace The Blue's heading, and prepare to cross the river."),
                Site(layout, MissionSiteKind.River, Point(-4, 47.5f), ice, "River Crossing", "Use cold to bridge the river. Ice leaves visible tracks."),
                Site(layout, MissionSiteKind.Camp, Point(-12, 64), neutral, "Shelter Camp", "1 warm, 2 cook, 3 hide traces, R rest when Titan is far."),
                Site(layout, MissionSiteKind.Gate, Point(-6, 135), neutral, "Outer Wall Gate", "Report back and rally with the kingdom to intercept."),
                Site(layout, MissionSiteKind.Defense, Point(5, 131), orange, "Intercept Zone", "Enter once The Blue and branch requirements are ready.")
            };
            for (int i = 0; i < tuning.eggSlots.Length; ++i)
                sites.Add(Site(layout, MissionSiteKind.Egg, tuning.eggSlots[i], citizen, "Egg Stash " + (i + 1),
                    "Hide the egg, step back, and watch The Blue approach.", i));

            var witnessViews = new List<MissionWitnessView>();
            foreach (var route in tuning.witnesses)
            {
                var go = Primitive(layout, route.label, PrimitiveType.Capsule, route.post, new Vector3(.7f, .85f, .7f),
                    route.Military ? orange : citizen, route.Military);
                go.layer = ActorLayer;
                go.transform.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sign(route.post.x) * .75f, 0, -1));
                if (route.Military) Target(go, MissionCombatRole.Guard, route.id);
                var observer = go.AddComponent<MissionWitnessView>();
                var profile = Required<ReactionProfile>("Assets/MochiGrove/NpcReaction/Content/" + (route.Military ? "Scout" : "Civilian") + ".asset");
                Set(observer, "eyes", Node(go.transform, "Eyes", route.post + Vector3.up * .65f));
                Set(observer, "reaction", profile);
                String(observer, "witnessId", route.id);
                Mask(observer, "occlusionMask", 1 << BlockerLayer);
                witnessViews.Add(observer);
            }

            Set(host, "tuning", tuning); Set(host, "playerCatalog", catalog); Set(host, "playerPrefab", player);
            Set(host, "ration", Required<FoundationItem>(Foundation + "/Authoring/food.travel-ration.asset"));
            Set(host, "bindings", bindings); Set(host, "view", view); Set(host, "hubSpawn", hub); Set(host, "fieldSpawn", field);
            Set(host, "tabby", duel.transform); Set(host, "projectiles", projectileRoot); Set(host, "staging", staging);
            Set(host, "titan", lure); Set(host, "titanTarget", titanTarget); Set(host, "trialTarget", trial);
            Set(host, "bridge", bridge); Set(host, "egg", egg);
            Mask(host, "blockers", 1 << BlockerLayer); Array(host, "witnesses", witnessViews); Array(host, "sites", sites);
            WireExpedition(host);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save mission scene.");
            AssetDatabase.SaveAssets();
        }

        private static WitnessSchedule[] Routes() => new[]
        {
            Route("guard-a", "Patrol Guard", WitnessRole.Guard, 1, 3, 33, 0, 25),
            Route("guard-b", "Riverbank Guard", WitnessRole.Guard, 1, -5, 78, 8, 19),
            Route("guard-c", "Outpost Guard", WitnessRole.Guard, 1, 6, 114, 25, 18),
            Route("officer", "Guard Captain", WitnessRole.SeniorGuard, 1, 13, 115, 27, 18),
            Route("group-a", "Riverside Group", WitnessRole.CivilianGroup, 30, -6, 98, 13, 6),
            Route("group-b", "Plains Group", WitnessRole.CivilianGroup, 25, 7, 102, 17, 6),
            Route("group-c", "Slope Group", WitnessRole.CivilianGroup, 36, -10, 106, 20, 6),
            Route("group-d", "Outer Wall Group", WitnessRole.CivilianGroup, 42, 10, 109, 24, 6),
            Route("trusted", "Trusted Courier", WitnessRole.Trusted, 1, 16, 109, 26, 9),
            Route("wall", "Wall Townsfolk", WitnessRole.WallPublic, 1, 0, 136, 0, 0)
        };

        private static WitnessSchedule Route(string id, string label, WitnessRole role, int count, float x, float z, float time, float delay) =>
            new WitnessSchedule { id = id, label = label, role = role, people = count,
                post = Point(x, z) + Vector3.up * .86f, home = Point(Mathf.Sign(x) * 16, 144) + Vector3.up * .86f,
                departure = time, reactionDelay = delay, fieldDuration = 125, recurrence = 145, transit = 6 };

        public static void BuildWindows()
        {
            var directory = System.Environment.GetEnvironmentVariable("MOCHI_TITAN_PLAYER_OUTPUT");
            if (string.IsNullOrWhiteSpace(directory) || !Path.IsPathRooted(directory))
                throw new InvalidOperationException("Set MOCHI_TITAN_PLAYER_OUTPUT.");
            Directory.CreateDirectory(directory);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, target = BuildTarget.StandaloneWindows64,
                locationPathName = Path.Combine(directory, "HeoDaDenTheBlue.exe"), options = BuildOptions.Development
            });
            File.WriteAllText(Path.Combine(directory, "build-summary.json"), $"{{\"result\":\"{report.summary.result}\",\"errors\":{report.summary.totalErrors},\"warnings\":{report.summary.totalWarnings},\"bytes\":{report.summary.totalSize}}}");
            if (report.summary.result != BuildResult.Succeeded) throw new IOException("The Blue Windows build failed.");
        }

        private static Vector3 Point(float x, float z) => new Vector3(x, 0, z);
        private static Transform Node(Transform parent, string name, Vector3 position)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.position = position;
            return node;
        }
        private static Material ColorAsset(string name, Color color)
        {
            string path = Content + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) return existing;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
        private static GameObject Box(Transform root, string name, Vector3 point, Vector3 size, Material mat, bool collision = true) =>
            Primitive(root, name, PrimitiveType.Cube, point, size, mat, collision);
        private static GameObject Primitive(Transform parent, string name, PrimitiveType primitive, Vector3 point, Vector3 size, Material mat, bool collision)
        {
            var node = GameObject.CreatePrimitive(primitive);
            node.name = name;
            node.transform.SetParent(parent, false);
            node.transform.position = point;
            node.transform.localScale = size;
            node.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collision) Object.DestroyImmediate(node.GetComponent<Collider>());
            return node;
        }
        private static MissionSite Site(Transform root, MissionSiteKind kind, Vector3 point, Material color, string name, string details, int slot = 0)
        {
            var node = Box(root, name, point + Vector3.up * .4f, new Vector3(.66f, .8f, .66f), color, false);
            var site = node.AddComponent<MissionSite>();
            Fields(site, fields =>
            {
                fields.FindProperty("kind").enumValueIndex = (int)kind;
                fields.FindProperty("title").stringValue = name;
                fields.FindProperty("description").stringValue = details;
                fields.FindProperty("eggSlot").intValue = slot;
            });
            return site;
        }
        private static ReactionTarget ReactionTarget(Transform root, string name, params float[] heights)
        {
            var target = root.gameObject.AddComponent<ReactionTarget>();
            String(target, "identity", name);
            Array(target, "samples", heights.Select((height, i) => Node(root, "Sight sample " + i, root.position + Vector3.up * height)).ToArray());
            return target;
        }
        private static void Target(GameObject go, MissionCombatRole role, string id = "")
        {
            var target = go.AddComponent<MissionCombatTarget>();
            Fields(target, fields =>
            {
                fields.FindProperty("role").enumValueIndex = (int)role;
                fields.FindProperty("witnessId").stringValue = id;
            });
            go.AddComponent<Hurtbox>().Bind(target);
        }
        private static void Set(Object target, string field, Object value) => Fields(target, s => s.FindProperty(field).objectReferenceValue = value);
        private static void String(Object target, string field, string value) => Fields(target, s => s.FindProperty(field).stringValue = value);
        private static void Mask(Object target, string field, int mask) => Fields(target, s => s.FindProperty(field).intValue = mask);
        private static void Array<T>(Object obj, string field, IReadOnlyList<T> values) where T : Object => Fields(obj, s =>
        {
            var array = s.FindProperty(field);
            array.arraySize = values.Count;
            for (int i = 0; i < values.Count; ++i) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        });
        private static void Fields(Object obj, Action<SerializedObject> change)
        {
            var serialized = new SerializedObject(obj);
            change(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        private static T Required<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) is T asset && asset ? asset : throw new InvalidOperationException("Missing asset " + path);
    }
}
