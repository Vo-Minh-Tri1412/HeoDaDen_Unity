using System.IO;
using MochiGrove.Environment.Integration;
using MochiGrove.Training.Runtime;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;

namespace MochiGrove.Environment.Editor
{
    public static class EnvironmentReadabilityUI
    {
        public static void Apply(TrainingEntry entry)
        {
            var hud = (TrainingHUD)new SerializedObject(entry).FindProperty("hud").objectReferenceValue;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var panel = Panel(hud.transform, "DrawingFeedbackPanel", new Vector2(0.5f, 0.28f), Vector2.zero, new Vector2(850, 70));
            var feedback = Text(panel, "DrawingFeedback", "Giữ chuột phải → giữ Q → vẽ nét mềm → thả Q", font, 27);
            EnvironmentAssetFiles.Reference(hud, "drawingFeedback", feedback); EnvironmentAssetFiles.Reference(hud, "drawingFeedbackPanel", panel.gameObject);
            var cursor = (RectTransform)new SerializedObject(hud).FindProperty("drawingCursor").objectReferenceValue; cursor.sizeDelta = new Vector2(24, 24);
            var controls = hud.transform.Find("Controls").GetComponent<UnityEngine.UI.Text>();
            controls.text = "THỬ PHÉP BĂNG\n1. Giữ chuột phải để ngắm DUMMY hoặc khay NƯỚC.\n2. Giữ Q, rê chuột thành một nét mềm.\n3. Thả Q để phóng; có thể thả chuột phải cùng lúc.\nXanh sáng: đường hợp lệ • Đỏ: bị vật cản chắn\nWASD: di chuyển • Esc: thiết bị nóng/lạnh và đặt lại";
            controls.fontSize = 21; controls.rectTransform.anchoredPosition = new Vector2(24, 175); controls.rectTransform.sizeDelta = new Vector2(1000, 175);
            var probe = hud.GetComponentInChildren<EnvironmentProbeHUD>(true);
            if (probe != null)
            {
                probe.transform.Find("Title").GetComponent<UnityEngine.UI.Text>().text = "NƯỚC — QUAN SÁT ĐÓNG BĂNG";
                foreach (string name in new[] { "CountersLabel", "ActiveNodes", "SourcesLabel", "Sources" })
                { var child = probe.transform.Find(name); if (child != null) child.gameObject.SetActive(false); }
                probe.transform.Find("PhaseLabel").GetComponent<UnityEngine.UI.Text>().text = "BĂNG  ←  PHẦN NƯỚC CÒN LỎNG  →  NƯỚC";
            }
            Credits(hud, font);
        }
        private static void Credits(TrainingHUD hud, Font font)
        {
            var menu = (GameObject)new SerializedObject(hud).FindProperty("menu").objectReferenceValue;
            var credits = Panel(menu.transform, "SurfaceCredits", Vector2.one * 0.5f, Vector2.zero, new Vector2(1400, 860));
            credits.GetComponent<UnityEngine.UI.Image>().color = new Color(0.02f, 0.04f, 0.06f, 0.99f);
            var text = Text(credits, "Credits", "SURFACE TEXTURES / PATCH\n\n" + File.ReadAllText(EnvironmentReadabilityAssets.Textures + "CREDITS.md"), font, 23);
            text.alignment = TextAnchor.UpperLeft; text.rectTransform.offsetMin = new Vector2(50, 130); text.rectTransform.offsetMax = new Vector2(-50, -60);
            var close = Button(credits, "CloseCredits", "Đóng", new Vector2(0.5f, 0), new Vector2(0, 65), font);
            close.onClick.RemoveAllListeners(); while (close.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(close.onClick, 0);
            UnityEventTools.AddBoolPersistentListener(close.onClick, credits.gameObject.SetActive, false);
            var open = Button(menu.transform, "OpenSurfaceCredits", "Nguồn texture", new Vector2(1, 0), new Vector2(-180, 45), font);
            open.onClick.RemoveAllListeners(); while (open.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(open.onClick, 0);
            UnityEventTools.AddBoolPersistentListener(open.onClick, credits.gameObject.SetActive, true); credits.gameObject.SetActive(false);
        }
        private static UnityEngine.UI.Button Button(Transform parent, string name, string label, Vector2 anchor, Vector2 position, Font font)
        {
            var rect = Panel(parent, name, anchor, position, new Vector2(280, 54));
            var button = rect.GetComponent<UnityEngine.UI.Button>(); if (button == null) button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = rect.GetComponent<UnityEngine.UI.Image>(); button.targetGraphic.raycastTarget = true;
            Text(rect, "Label", label, font, 22); return button;
        }
        private static RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var found = parent.Find(name); var rect = found != null ? found.GetComponent<RectTransform>() : new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = anchor; rect.pivot = Vector2.one * 0.5f;
            rect.anchoredPosition = position; rect.sizeDelta = size;
            var background = rect.GetComponent<UnityEngine.UI.Image>(); if (background == null) background = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            background.color = new Color(0.025f, 0.07f, 0.1f, 0.85f); background.raycastTarget = false; return rect;
        }
        private static UnityEngine.UI.Text Text(Transform parent, string name, string text, Font font, int size)
        {
            var found = parent.Find(name); var rect = found != null ? found.GetComponent<RectTransform>() : new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = new Vector2(16, 8); rect.offsetMax = new Vector2(-16, -8);
            var value = rect.GetComponent<UnityEngine.UI.Text>(); if (value == null) value = rect.gameObject.AddComponent<UnityEngine.UI.Text>();
            value.font = font; value.fontSize = size; value.text = text; value.alignment = TextAnchor.MiddleCenter;
            value.color = Color.white; value.raycastTarget = false; value.verticalOverflow = VerticalWrapMode.Overflow; return value;
        }
    }
}
