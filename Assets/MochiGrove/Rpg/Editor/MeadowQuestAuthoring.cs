using System;
using System.IO;
using System.Linq;
using MochiGrove.Rpg.Runtime;
using MochiGrove.Rpg.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MochiGrove.Rpg.Editor
{
    public static class MeadowQuestAuthoring
    {
        private const string Content = RpgMeadowBuilder.Root + "/Content/";

        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play first.");
            if (File.Exists(Content + "KingDelivery.asset") || File.Exists(Content + "KingDialogue.asset"))
                throw new InvalidOperationException("Preserve the existing quest authoring.");
            var previous = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath(RpgMeadowBuilder.ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(RpgMeadowBuilder.ScenePath, OpenSceneMode.Additive);
            if (scene.isDirty) throw new InvalidOperationException("Save existing RPG scene edits before authoring.");
            SceneManager.SetActiveScene(scene);
            try
            {
                var entry = scene.GetRootGameObjects().Select(root => root.GetComponent<RpgEntry>()).Single(x => x);
                var house = scene.GetRootGameObjects().Single(root => root.name == "Meadow House");
                var quest = ScriptableObject.CreateInstance<DeliveryQuest>();
                RpgMeadowBuilder.Set(quest, fields =>
                {
                    fields.FindProperty("stableId").stringValue = "quest.meadow.king.blessing";
                    fields.FindProperty("title").stringValue = "Lời chúc phúc cho Quốc Vương";
                    fields.FindProperty("objective").stringValue = "Giao 1 Lời chúc phúc cho Quốc Vương.";
                    RpgMeadowBuilder.Ref(fields, "requiredItem", AssetDatabase.LoadAssetAtPath<ItemDefinition>(Content + "Blessing.asset"));
                });
                AssetDatabase.CreateAsset(quest, Content + "KingDelivery.asset");
                var dialogue = ScriptableObject.CreateInstance<QuestDialogue>();
                RpgMeadowBuilder.Set(dialogue, fields =>
                {
                    fields.FindProperty("speaker").stringValue = "Quốc Vương";
                    fields.FindProperty("offer").stringValue = "Chào người lữ hành. Nếu đã gặp người đưa tin, hãy mang Lời chúc phúc đến cho ta.";
                    fields.FindProperty("missingItem").stringValue = "Ta vẫn đang đợi Lời chúc phúc. Hãy tìm vật phẩm trên bàn trong nhà.";
                    fields.FindProperty("readyToDeliver").stringValue = "Ta nhận ra vật chứng này. Con có muốn giao Lời chúc phúc cho ta không?";
                    fields.FindProperty("completed").stringValue = "Ta đã nhận Lời chúc phúc. Cảm ơn con. Nhiệm vụ đã hoàn thành.";
                    fields.FindProperty("deliverLabel").stringValue = "Giao Lời chúc phúc";
                });
                AssetDatabase.CreateAsset(dialogue, Content + "KingDialogue.asset");
                AddNpc(scene, house.transform, quest, dialogue);
                AddUi(entry, scene);
                entry.ValidateContent();
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save RPG scene.");
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void AddNpc(Scene scene, Transform house, DeliveryQuest quest, QuestDialogue dialogue)
        {
            var npc = new GameObject("Quốc Vương · NPC");
            npc.transform.SetParent(house, false);
            npc.transform.localPosition = new Vector3(-2.75f, .30f, -18.6f);
            npc.transform.localRotation = Quaternion.Euler(0, 85, 0);
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MochiGrove/Training/Art/Knight/knight.glb");
            if (!modelAsset) throw new InvalidOperationException("Existing knight placeholder is missing.");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, scene);
            model.transform.SetParent(npc.transform, false);
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new InvalidOperationException("NPC needs a visible model.");
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            model.transform.localScale *= 1.75f / bounds.size.y;
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            model.transform.position += Vector3.up * (npc.transform.position.y - bounds.min.y);
            var marker = new GameObject("Conversation Point").transform;
            marker.SetParent(npc.transform, false);
            marker.localPosition = Vector3.up * 1.2f;
            var giver = npc.AddComponent<NpcQuestGiver>();
            RpgMeadowBuilder.Set(giver, fields =>
            {
                RpgMeadowBuilder.Ref(fields, "quest", quest);
                RpgMeadowBuilder.Ref(fields, "dialogue", dialogue);
                RpgMeadowBuilder.Ref(fields, "conversationPoint", marker);
            });
        }

        private static void AddUi(RpgEntry entry, Scene scene)
        {
            var canvas = scene.GetRootGameObjects().Select(root => root.GetComponent<Canvas>()).Single(x => x);
            var backdrop = Rect(canvas.transform, "Quest Conversation", Vector2.zero, new Vector2(780, 294));
            backdrop.anchorMin = backdrop.anchorMax = new Vector2(.5f, 0);
            backdrop.anchoredPosition = new Vector2(0, 188);
            backdrop.gameObject.AddComponent<Image>().color = new Color(.045f, .09f, .08f, .98f);
            var speaker = Label(backdrop, "Speaker", new Vector2(0, 104), new Vector2(700, 45), 32);
            var title = Label(backdrop, "Quest title", new Vector2(0, 62), new Vector2(700, 36), 20);
            title.color = new Color(.91f, .75f, .46f);
            var line = Label(backdrop, "Line", new Vector2(0, 1), new Vector2(700, 80), 23);
            var action = Button(backdrop, "Advance", new Vector2(-190, -94), out var actionLabel);
            var leave = Button(backdrop, "Close", new Vector2(190, -94), out var leaveLabel);
            var tracker = Label(canvas.transform, "Quest objective", Vector2.zero, new Vector2(400, 104), 20);
            tracker.rectTransform.anchorMin = tracker.rectTransform.anchorMax = new Vector2(0, 1);
            tracker.rectTransform.pivot = new Vector2(0, 1);
            tracker.rectTransform.anchoredPosition = new Vector2(24, -25);
            tracker.alignment = TextAnchor.UpperLeft;
            tracker.gameObject.AddComponent<Outline>().effectColor = Color.black;
            var presenter = backdrop.gameObject.AddComponent<QuestDialoguePresenter>();
            RpgMeadowBuilder.Set(presenter, s =>
            {
                RpgMeadowBuilder.Ref(s, "speaker", speaker); RpgMeadowBuilder.Ref(s, "title", title);
                RpgMeadowBuilder.Ref(s, "line", line); RpgMeadowBuilder.Ref(s, "action", action);
                RpgMeadowBuilder.Ref(s, "actionLabel", actionLabel); RpgMeadowBuilder.Ref(s, "leaveLabel", leaveLabel);
            });
            RpgMeadowBuilder.Set(entry, s =>
            {
                RpgMeadowBuilder.Ref(s, "conversation", presenter);
                RpgMeadowBuilder.Ref(s, "leaveConversation", leave);
                RpgMeadowBuilder.Ref(s, "questTracker", tracker);
            });
            backdrop.gameObject.SetActive(false);
        }

        private static Button Button(Transform parent, string name, Vector2 position, out Text label)
        {
            var rect = Rect(parent, name, position, new Vector2(320, 50));
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(.14f, .26f, .20f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            label = Label(rect, "Label", Vector2.zero, rect.sizeDelta, 21);
            label.alignment = TextAnchor.MiddleCenter;
            return button;
        }

        private static Text Label(Transform parent, string name, Vector2 position, Vector2 size, int fontSize)
        {
            var text = Rect(parent, name, position, size).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.color = new Color(.97f, .91f, .78f);
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
    }
}
