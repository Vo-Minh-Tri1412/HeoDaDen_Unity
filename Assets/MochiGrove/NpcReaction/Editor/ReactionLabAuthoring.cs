using System;
using System.IO;
using MochiGrove.NpcReaction.Demo;
using MochiGrove.NpcReaction.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MochiGrove.NpcReaction.Editor
{
    public static class ReactionLabAuthoring
    {
        private const string Root = "Assets/MochiGrove/NpcReaction";
        public const string ScenePath = Root + "/Scenes/ReactionLab.unity";

        [MenuItem("MochiGrove/NPC/Open Reaction Lab")]
        public static void Open()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        public static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(ScenePath))
                throw new InvalidOperationException("Create only when the authored lab does not exist.");
            foreach (string folder in new[] { "Scenes", "Content" })
                if (!AssetDatabase.IsValidFolder(Root + "/" + folder)) AssetDatabase.CreateFolder(Root, folder);
            var previous = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(previous.path))
            {
                if (!Application.isBatchMode || previous.isDirty) throw new InvalidOperationException("Save the active untitled scene first.");
                previous = EditorSceneManager.OpenScene("Assets/MochiGrove/Rpg/Scenes/RpgMeadow.unity", OpenSceneMode.Single);
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                Material ground = Material("Ground", new Color(.19f, .26f, .31f));
                Material wall = Material("Occluder", new Color(.42f, .48f, .55f));
                Material gold = Material("Civilian", new Color(.9f, .61f, .23f));
                Material green = Material("Scout", new Color(.32f, .82f, .62f));
                Material red = Material("Small Target", new Color(.99f, .45f, .40f));
                Material blue = Material("Tall Target", new Color(.29f, .63f, .95f));
                Material amber = Material("Cue", new Color(.98f, .87f, .19f));
                Box("Ground", new Vector3(0, -.25f, 0), new Vector3(25, .5f, 25), ground, true);
                var low = Box("Low wall · 1.9m", new Vector3(0, .95f, 0), new Vector3(15, 1.9f, .45f), wall, true);
                var high = Box("High wall · 7m", new Vector3(0, 3.5f, 0), new Vector3(15, 7, .45f), wall, true);
                var small = Target("mục tiêu nhỏ", new Vector3(0, 0, 5), 1.65f, .65f, red);
                var tall = Target("mục tiêu cao", new Vector3(0, 0, 5), 5.8f, 1.75f, blue);
                var cueMarker = Box("Noise marker", new Vector3(1.0f, .08f, 2.8f), new Vector3(.9f, .13f, .9f), amber, false);
                var refuge = Point("Safe retreat", new Vector3(-4, 0, -8.9f));
                Box("Retreat marker", refuge.position + Vector3.up * .035f, new Vector3(1.4f, .05f, 1.4f), gold, false);
                var patrol = new[] { Point("Patrol A", new Vector3(2.55f, 0, -3.7f)), Point("Patrol B", new Vector3(2.15f, 0, -8.15f)) };
                var civil = Observer("Thường dân", new Vector3(-2, 0, -6), gold, CreateProfile(true), tall, refuge, Array.Empty<Transform>());
                var scout = Observer("Trinh sát", new Vector3(2, 0, -6), green, CreateProfile(false), tall, null, patrol);
                CreateCameraAndLight();

                var canvas = new GameObject("Reaction UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvas.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1280, 720);
                scaler.matchWidthOrHeight = .5f;
                Text header = Panel(canvas.transform, "Scenario", new Vector2(0, 1), new Vector2(18, -14), new Vector2(600, 46), 24, "");
                Text civilState = Panel(canvas.transform, "Civilian", new Vector2(0, 1), new Vector2(18, -68), new Vector2(290, 119), 18, "");
                Text scoutState = Panel(canvas.transform, "Scout", new Vector2(0, 1), new Vector2(318, -68), new Vector2(300, 119), 18, "");
                Text reports = Panel(canvas.transform, "Reports", new Vector2(1, 1), new Vector2(-18, -14), new Vector2(436, 121), 16, "Chưa có báo cáo");
                Panel(canvas.transform, "Controls", new Vector2(0, 0), new Vector2(18, 16), new Vector2(810, 68), 18,
                    "1  Thoáng   2  Vách thấp / nhỏ   3  Vách thấp / cao   4  Vách cao\nN  Phát dấu hiệu   H  Ẩn mục tiêu   R  Đặt lại cả hai NPC và bộ nhớ");
                var lab = new GameObject("Reaction Lab").AddComponent<ReactionLab>();
                Set(lab, s =>
                {
                    Ref(s, "civilian", civil); Ref(s, "scout", scout);
                    Ref(s, "smallTarget", small); Ref(s, "tallTarget", tall);
                    Ref(s, "lowWall", low); Ref(s, "highWall", high); Ref(s, "clueMarker", cueMarker);
                    Ref(s, "scenario", header); Ref(s, "civilianState", civilState); Ref(s, "scoutState", scoutState);
                    Ref(s, "reports", reports);
                });
                small.gameObject.SetActive(false);
                low.SetActive(false);
                cueMarker.SetActive(false);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save Reaction Lab.");
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static ReactionProfile CreateProfile(bool civilian)
        {
            string name = civilian ? "Civilian" : "Scout";
            var profile = ScriptableObject.CreateInstance<ReactionProfile>();
            ReactionCondition[] conditions = { ReactionCondition.ConfirmedVisible, ReactionCondition.Visible,
                ReactionCondition.RemembersSight, ReactionCondition.HasClue, ReactionCondition.Always };
            ReactionAction[] actions = civilian
                ? new[] { ReactionAction.PublicWarning, ReactionAction.Watch, ReactionAction.Withdraw, ReactionAction.Withdraw, ReactionAction.Stand }
                : new[] { ReactionAction.InternalReport, ReactionAction.Watch, ReactionAction.Track, ReactionAction.Investigate, ReactionAction.Patrol };
            Set(profile, s =>
            {
                var rules = s.FindProperty("rules");
                rules.arraySize = conditions.Length;
                for (int i = 0; i < conditions.Length; i++)
                {
                    var item = rules.GetArrayElementAtIndex(i);
                    var all = item.FindPropertyRelative("all");
                    all.arraySize = 1;
                    all.GetArrayElementAtIndex(0).enumValueIndex = (int)conditions[i];
                    item.FindPropertyRelative("action").enumValueIndex = (int)actions[i];
                }
            });
            AssetDatabase.CreateAsset(profile, Root + "/Content/" + name + ".asset");
            return profile;
        }

        private static NpcReactionAgent Observer(string name, Vector3 position, Material material,
            ReactionProfile profile, ReactionTarget target, Transform refuge, Transform[] patrol)
        {
            var root = Point(name, position);
            root.gameObject.layer = 2;
            var body = Box("Body", position + Vector3.up * .9f, new Vector3(.65f, 1.8f, .65f), material, false);
            body.transform.SetParent(root, true);
            var eye = Point("Eyes", position + Vector3.up * 1.55f);
            eye.SetParent(root, true);
            var front = Box("Facing marker", eye.position + Vector3.forward * .36f, new Vector3(.17f, .12f, .13f), material, false);
            front.transform.SetParent(root, true);
            var agent = root.gameObject.AddComponent<NpcReactionAgent>();
            var motor = root.GetComponent<CharacterController>();
            motor.center = Vector3.up * .9f;
            motor.height = 1.8f;
            motor.radius = .32f;
            Set(agent, s =>
            {
                Ref(s, "profile", profile); Ref(s, "eyes", eye); Ref(s, "refuge", refuge); Ref(s, "watchedTarget", target);
                s.FindProperty("blockerMask").intValue = 1;
                s.FindProperty("automatic").boolValue = false;
                AssignArray(s.FindProperty("patrol"), patrol);
            });
            return agent;
        }

        private static ReactionTarget Target(string name, Vector3 position, float height, float width, Material material)
        {
            var root = Point(name, position);
            var body = Box("Proxy", position + Vector3.up * height * .5f, new Vector3(width, height, width), material, false);
            body.transform.SetParent(root, true);
            var points = new Transform[3];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = Point("Sight sample " + i, position + Vector3.up * (height * (.92f - .27f * i)));
                points[i].SetParent(root, true);
            }
            var target = root.gameObject.AddComponent<ReactionTarget>();
            Set(target, s =>
            {
                s.FindProperty("identity").stringValue = name;
                AssignArray(s.FindProperty("samples"), points);
            });
            return target;
        }

        private static void CreateCameraAndLight()
        {
            var camera = Point("Main Camera", new Vector3(10.8f, 14.8f, -18.6f)).gameObject.AddComponent<Camera>();
            camera.transform.LookAt(new Vector3(0, 1.5f, 0));
            camera.backgroundColor = new Color(.09f, .12f, .16f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.fieldOfView = 46;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(47, -35, 0);
        }

        private static Material Material(string name, Color tint)
        {
            string path = Root + "/Content/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) return existing;
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", tint);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Transform Point(string name, Vector3 point)
        {
            var value = new GameObject(name).transform;
            value.position = point;
            return value;
        }

        private static GameObject Box(string name, Vector3 position, Vector3 size, Material material, bool solid)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetPositionAndRotation(position, Quaternion.identity);
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
            return box;
        }

        private static Text Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, int fontSize, string message)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            panel.SetParent(parent, false);
            panel.anchorMin = panel.anchorMax = panel.pivot = anchor;
            panel.anchoredPosition = position;
            panel.sizeDelta = size;
            panel.GetComponent<Image>().color = new Color(.036f, .059f, .085f, .96f);
            var textNode = new GameObject("Text", typeof(RectTransform), typeof(Text));
            var textRect = (RectTransform)textNode.transform;
            textRect.SetParent(panel, false);
            textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12, 5); textRect.offsetMax = new Vector2(-12, -5);
            var text = textNode.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.color = new Color(.92f, .95f, 1);
            text.alignment = TextAnchor.MiddleLeft;
            text.text = message;
            return text;
        }

        private static void Set(UnityEngine.Object target, Action<SerializedObject> edit)
        {
            var fields = new SerializedObject(target);
            edit(fields);
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Ref(SerializedObject fields, string field, UnityEngine.Object value) =>
            fields.FindProperty(field).objectReferenceValue = value;

        private static void AssignArray(SerializedProperty property, Transform[] values)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
