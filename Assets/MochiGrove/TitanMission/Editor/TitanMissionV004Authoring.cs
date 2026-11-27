using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Gameplay.Runtime.View;
using MochiGrove.NpcReaction.Runtime;
using MochiGrove.TitanMission.Integration;
using MochiGrove.TitanMission.Runtime;
using MochiGrove.World.Editor;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        private const string V004 = Content + "/V004";
        private const string RouteScene = V004 + "/TheBlueV004.unity";
        private const string IslandAssets = "Assets/MochiGrove/World/Generated/v004";
        private const string SurveyPath = V004 + "/Survey.json";

        [MenuItem("MochiGrove/The Blue/Open v004 Route")]
        public static void OpenRoute()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(RouteScene);
        }

        public static void BuildRouteWindows()
        {
            string output = System.Environment.GetEnvironmentVariable("MOCHI_TITAN_PLAYER_OUTPUT");
            if (string.IsNullOrWhiteSpace(output) || !Path.IsPathRooted(output))
                throw new InvalidOperationException("Set an absolute MOCHI_TITAN_PLAYER_OUTPUT.");
            WorldPlayerBuild.BuildScene(output, RouteScene, "HeoDaDenTheBlueV004.exe");
        }

        public static void CreateRoute()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(RouteScene))
                throw new InvalidOperationException("Preserve an existing route scene and exit play mode.");
            var survey = JsonUtility.FromJson<TitanV004Survey>(File.ReadAllText(SurveyPath));
            if (survey == null || survey.eggs == null || survey.eggs.Length < 3 || survey.eggNames == null ||
                survey.eggNames.Length != survey.eggs.Length || survey.witnesses == null || survey.witnesses.Length < 2 ||
                survey.textureCells == null || survey.textureCells.Length == 0 || survey.animals == null ||
                survey.channelLength <= 0 || survey.bridgeWidth <= 0 || !float.IsFinite(survey.waterY))
                throw new InvalidDataException("The authored v004 survey is incomplete.");
            if (!AssetDatabase.CopyAsset(ScenePath, RouteScene)) throw new IOException("Unable to create the v004 route from Expedition.");
            var scene = EditorSceneManager.OpenScene(RouteScene, OpenSceneMode.Single);
            var host = scene.GetRootGameObjects().Select(root => root.GetComponent<TitanMissionHost>()).Single(value => value);
            var fields = new SerializedObject(host);
            var baseTuning = (MissionTuning)fields.FindProperty("tuning").objectReferenceValue;
            var titan = (TitanLure)fields.FindProperty("titan").objectReferenceValue;
            var player = (Transform)fields.FindProperty("fieldSpawn").objectReferenceValue;
            var view = (ThirdPersonView)fields.FindProperty("view").objectReferenceValue;
            var bridge = (GameObject)fields.FindProperty("bridge").objectReferenceValue;
            var horse = (Transform)fields.FindProperty("horse").objectReferenceValue;
            var expedition = host.transform.Find("Expedition");
            var chicken = expedition.GetComponentsInChildren<WildlifeActor>(true);
            if (chicken.Length != survey.animals.Length) throw new InvalidOperationException("Wildlife survey count must match Expedition.");
            foreach (var component in host.GetComponents<MissionVerification>()) Object.DestroyImmediate(component);

            var world = CopyWorld(scene);
            var island = world.Definition;
            Vector3 Ground(Vector2 point) => GroundAt(island, point);
            player.position = Ground(survey.player) + Vector3.up * .1f;
            Set(host, "hubSpawn", player);
            titan.transform.position = Ground(survey.titan);
            var exit = Node(host.transform, "Plains exit", Ground(survey.plainExit));

            var tuning = Object.Instantiate(baseTuning);
            tuning.eggSlots = survey.eggs.Select(Ground).ToArray();
            tuning.witnesses = survey.witnesses.Select(entry => new WitnessSchedule
            {
                id = entry.id, label = entry.label, role = entry.guard ? WitnessRole.Guard : WitnessRole.Trusted, people = 1,
                post = Ground(entry.post) + Vector3.up * .86f, home = Ground(entry.home) + Vector3.up * .86f,
                useReturnWaypoint = entry.via, returnWaypoint = entry.via ? Ground(entry.waypoint) : Vector3.zero,
                departure = entry.departure, fieldDuration = 180, recurrence = 210, transit = entry.transit, reactionDelay = entry.delay
            }).ToArray();
            tuning.lureRange = survey.lureRange;
            tuning.safeDistance = 8;
            tuning.scoutRange = 105;
            tuning.restDuration = 8;
            tuning.expedition = Object.Instantiate(baseTuning.expedition);
            tuning.expedition.mountOrigin = Ground(survey.horse);
            horse.position = tuning.expedition.mountOrigin;
            for (int i = 0; i < chicken.Length; i++)
            {
                tuning.expedition.wildlife[i].origin = Ground(survey.animals[i]);
                chicken[i].transform.position = tuning.expedition.wildlife[i].origin;
            }
            AssetDatabase.CreateAsset(tuning.expedition, V004 + "/RouteExpedition.asset");
            AssetDatabase.CreateAsset(tuning, V004 + "/RouteTuning.asset");
            Set(host, "tuning", tuning);

            var previousWitnesses = host.GetComponentsInChildren<MissionWitnessView>(true);
            foreach (var old in previousWitnesses) Object.DestroyImmediate(old.gameObject);
            foreach (var site in host.GetComponentsInChildren<MissionSite>(true)) Object.DestroyImmediate(site.gameObject);
            RetireGreybox(host.transform, bridge.transform);
            var sites = new List<MissionSite>();
            var hint = Required<Material>(Content + "/Station.mat");
            var green = Required<Material>(Content + "/Witness.mat");
            var orange = Required<Material>(Content + "/Guard.mat");
            var ice = Required<Material>(Content + "/Ice.mat");
            sites.Add(Site(host.transform, MissionSiteKind.Camp, Ground(survey.camp), hint,
                "Trại ven tuyết", "1 sưởi · 2 nấu · 3 màn tối · R nghỉ."));
            sites.Add(Site(host.transform, MissionSiteKind.River, Ground(survey.riverAction), ice,
                "Cầu băng", "E đóng băng lòng dẫn. Cầu nhanh và để lại dấu băng."));
            for (int i = 0; i < tuning.eggSlots.Length; i++)
                sites.Add(Site(host.transform, MissionSiteKind.Egg, tuning.eggSlots[i], green,
                    survey.eggNames[i], "E giấu trứng. Lùi xa khỏi đường đến của The Blue.", i));
            Array(host, "sites", sites);

            var observerViews = new List<MissionWitnessView>();
            for (int i = 0; i < survey.witnesses.Length; i++)
            {
                var entry = survey.witnesses[i];
                var schedule = tuning.witnesses[i];
                var appearance = entry.guard ? orange : green;
                var node = Primitive(host.transform, entry.label, PrimitiveType.Capsule, schedule.post,
                    new Vector3(.7f, .85f, .7f), appearance, false);
                node.layer = ActorLayer;
                node.transform.rotation = Quaternion.LookRotation((Ground(entry.faces) + Vector3.up * 3) - schedule.post);
                var profile = Object.Instantiate(Required<ReactionProfile>(
                    "Assets/MochiGrove/NpcReaction/Content/" + (entry.guard ? "Scout" : "Civilian") + ".asset"));
                Fields(profile, spec =>
                {
                    spec.FindProperty("sightRange").floatValue = entry.sightRange;
                    spec.FindProperty("fieldOfView").floatValue = entry.fieldOfView;
                });
                AssetDatabase.CreateAsset(profile, V004 + "/" + entry.id + "-sight.asset");
                var observer = node.AddComponent<MissionWitnessView>();
                Set(observer, "eyes", Node(node.transform, "Eyes", schedule.post + Vector3.up * .65f));
                Set(observer, "reaction", profile);
                String(observer, "witnessId", entry.id);
                Mask(observer, "occlusionMask", 1 << BlockerLayer);
                observerViews.Add(observer);
            }
            Array(host, "witnesses", observerViews);

            Vector3 start = Ground(survey.bridgeFrom);
            Vector3 finish = Ground(survey.bridgeTo);
            Vector3 flat = Vector3.ProjectOnPlane(finish - start, Vector3.up);
            if (flat.sqrMagnitude < 1 || Vector3.Angle(flat, finish - start) > 18)
                throw new InvalidOperationException("Surveyed bridge landings are too close or differ in elevation.");
            Quaternion heading = Quaternion.LookRotation(flat);
            Vector3 midpoint = (start + finish) * .5f;
            var water = MaterialAssetForRoute("Water sample", new Color(.26f, .44f, .54f), .48f);
            var surface = Box(host.transform, "Local channel water", new Vector3(midpoint.x, survey.waterY, midpoint.z),
                new Vector3(survey.channelLength, .025f, flat.magnitude), water, false);
            surface.transform.rotation = heading;
            bridge.transform.SetPositionAndRotation(midpoint - Vector3.up * .09f, Quaternion.LookRotation(finish - start));
            bridge.transform.localScale = new Vector3(survey.bridgeWidth, .30f, Vector3.Distance(start, finish) + 2.1f);
            bridge.SetActive(false);
            var field = host.gameObject.AddComponent<TitanV004Field>();
            Set(field, "world", world);
            Set(field, "bootFocus", Node(world.transform, "Initial route focus", player.position));
            Set(field, "snowStart", player);
            Set(field, "plainExit", exit);
            Set(field, "iceDeck", bridge.GetComponent<BoxCollider>());
            Set(field, "channel", surface.transform);
            Fields(field, state =>
            {
                state.FindProperty("axisBoundsX").vector2Value = survey.boundsX;
                state.FindProperty("axisBoundsZ").vector2Value = survey.boundsZ;
            });
            Set(host, "field", field);
            var proof = host.gameObject.AddComponent<TitanV004Verification>();
            Set(proof, "host", host);
            Fields(proof, proofFields =>
            {
                IntegerList(proofFields.FindProperty("shortEggs"), survey.shortEggs);
                IntegerList(proofFields.FindProperty("bypassEggs"), survey.bypassEggs);
                var path = survey.bypassWalk ?? System.Array.Empty<Vector2>();
                var walk = proofFields.FindProperty("bypassWalk");
                walk.arraySize = path.Length;
                for (int i = 0; i < path.Length; i++) walk.GetArrayElementAtIndex(i).vector3Value = Ground(path[i]);
                proofFields.FindProperty("bridgeFrom").vector3Value = start;
                proofFields.FindProperty("bridgeTo").vector3Value = finish;
            });
            WireRouteLighting(scene, view);
            WireSurfaceLook(world, survey.textureCells);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Failed to save the route scene.");
            AssetDatabase.SaveAssets();
        }

        private static void IntegerList(SerializedProperty field, int[] values)
        {
            field.arraySize = values?.Length ?? 0;
            for (int i = 0; i < field.arraySize; i++) field.GetArrayElementAtIndex(i).intValue = values[i];
        }

        private static WorldStreamer CopyWorld(Scene destination)
        {
            const string foundation = "Assets/MochiGrove/PlayerFoundation/Scenes/PlayerFoundation.unity";
            var template = EditorSceneManager.OpenScene(foundation, OpenSceneMode.Additive);
            try
            {
                var original = template.GetRootGameObjects().Select(root => root.GetComponent<WorldStreamer>()).Single(value => value);
                var copy = Object.Instantiate(original.gameObject);
                copy.name = "Island v004 streaming";
                SceneManager.MoveGameObjectToScene(copy, destination);
                var world = copy.GetComponent<WorldStreamer>();
                world.enabled = false;
                foreach (var behaviour in copy.GetComponents<MonoBehaviour>())
                    if (behaviour != world) Object.DestroyImmediate(behaviour);
                foreach (var light in copy.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(light.gameObject);
                return world;
            }
            finally { EditorSceneManager.CloseScene(template, true); }
        }

        private static Vector3 GroundAt(IslandDefinition island, Vector2 point)
        {
            var ground = new Vector3(point.x, 0, point.y);
            if (!island.TryGetCell(ground, out var cell)) throw new InvalidDataException("Outside v004: " + point);
            var terrain = Required<TerrainData>($"{IslandAssets}/Terrain/Cell_{cell.x:D2}_{cell.y:D2}.asset");
            var basePoint = island.CellOrigin(cell);
            ground.y = basePoint.y + terrain.GetInterpolatedHeight((point.x - basePoint.x) / (float)island.CellSize,
                (point.y - basePoint.z) / (float)island.CellSize);
            return ground;
        }

        private static void RetireGreybox(Transform root, Transform bridge)
        {
            foreach (var child in root.Cast<Transform>().ToArray())
            {
                if (child == bridge) continue;
                if (child.name is "Hub · west of Ring 2" or "Snow route" or "Central Plains" or "Side ford for Tuxedo"
                    or "River" or "Screen · short" or "Screen · tall" or "Outer wall west" or "Outer wall east"
                    or "Defense markers" or "Scout trial beacon")
                    child.gameObject.SetActive(false);
            }
        }

        private static void WireRouteLighting(Scene scene, ThirdPersonView view)
        {
            var sun = scene.GetRootGameObjects().Select(root => root.GetComponent<Light>()).Single(light => light);
            sun.intensity = 1.12f;
            sun.color = new Color(1, .945f, .87f);
            sun.transform.rotation = Quaternion.Euler(42, -46, 0);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .86f;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.67f, .78f, .92f);
            RenderSettings.ambientEquatorColor = new Color(.53f, .60f, .68f);
            RenderSettings.ambientGroundColor = new Color(.32f, .37f, .45f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .00016f;
            RenderSettings.fogColor = new Color(.64f, .75f, .85f);
            RenderSettings.skybox = Required<Material>("Assets/MochiGrove/World/Authoring/v004/Sky.mat");
            view.Camera.farClipPlane = 17000;
        }

        private static void WireSurfaceLook(WorldStreamer world, Vector2Int[] cells)
        {
            const string snow = "Assets/MochiGrove/EnvironmentLookPreview/Textures/PowderSnow";
            const string meadow = "Assets/MochiGrove/PlayerEnvironment/Authoring/Textures/Meadow";
            var look = world.gameObject.AddComponent<TitanRouteTerrainLook>();
            Set(look, "world", world);
            Set(look, "snow", RouteTerrainLayer("Snow", snow, 3.4f, .18f, .23f));
            Set(look, "meadow", RouteTerrainLayer("Meadow", meadow + "Grass", 4.4f, .36f, .13f));
            Set(look, "rock", RouteTerrainLayer("Rock", meadow + "Rock", 8.1f, .48f, .19f));
            Fields(look, data =>
            {
                var array = data.FindProperty("cells");
                array.arraySize = cells.Length;
                for (int i = 0; i < cells.Length; i++) array.GetArrayElementAtIndex(i).vector2IntValue = cells[i];
            });
        }

        private static TerrainLayer RouteTerrainLayer(string name, string path, float tile, float normal, float smooth)
        {
            var layer = new TerrainLayer
            {
                name = name, diffuseTexture = Required<Texture2D>(path + "_Albedo.png"),
                normalMapTexture = Required<Texture2D>(path + "_Normal.png"), tileSize = Vector2.one * tile,
                normalScale = normal, smoothness = smooth, metallic = 0
            };
            AssetDatabase.CreateAsset(layer, V004 + "/" + name + ".terrainlayer");
            return layer;
        }

        private static Material MaterialAssetForRoute(string name, Color color, float smoothness)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, V004 + "/" + name + ".mat");
            return material;
        }
    }
}
