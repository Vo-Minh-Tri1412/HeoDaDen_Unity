using MochiGrove.Environment.Integration;
using MochiGrove.Training.Runtime;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.Environment.Editor
{
    public static class EnvironmentUIBuilder
    {
        public static void Build(TrainingEntry entry, EnvironmentWorldHost host, EnvironmentBody probe, EnvironmentThermalEmitter heat, EnvironmentThermalEmitter cold)
        {
            var training = (TrainingHUD)new SerializedObject(entry).FindProperty("hud").objectReferenceValue;
            var menu = (GameObject)new SerializedObject(training).FindProperty("menu").objectReferenceValue;
            // Editor-only native authoring. Runtime never generates Canvas/layout GameObjects.
            var panel = Rect(training.transform, "EnvironmentPanel", new Vector2(1, 1), new Vector2(-20, -20), new Vector2(440, 230));
            panel.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.02f, 0.04f, 0.06f, 0.88f);
            var hud = panel.gameObject.AddComponent<EnvironmentProbeHUD>(); var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Label(panel, "Title", "NHIỆT — vật mẫu nước", -10, new Vector2(420, 32), font, 23);
            var temperature = Label(panel, "Temperature", "Đang chuẩn bị...", -48, new Vector2(420, 35), font, 26);
            var status = Label(panel, "Status", "Dữ liệu hiệu chỉnh thử nghiệm", -88, new Vector2(420, 42), font, 18);
            var countLabel = Label(panel, "CountersLabel", "Mẫu hoạt động:", -136, new Vector2(160, 30), font, 18); countLabel.rectTransform.anchoredPosition = new Vector2(-265, -136);
            var nodes = Label(panel, "ActiveNodes", "0", -136, new Vector2(70, 30), font, 18); nodes.rectTransform.anchoredPosition = new Vector2(-185, -136);
            var sourceLabel = Label(panel, "SourcesLabel", "Nguồn:", -136, new Vector2(100, 30), font, 18); sourceLabel.rectTransform.anchoredPosition = new Vector2(-55, -136);
            var sources = Label(panel, "Sources", "0", -136, new Vector2(40, 30), font, 18);
            Label(panel, "PhaseLabel", "Phần chuyển pha:  0 rắn → 1 lỏng", -171, new Vector2(420, 26), font, 18);
            var sliderRect = Rect(panel, "LiquidFraction", new Vector2(1, 1), new Vector2(-12, -204), new Vector2(416, 14));
            sliderRect.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.1f, 0.15f, 0.2f);
            var fill = Rect(sliderRect, "Fill", new Vector2(0, 0), Vector2.zero, Vector2.zero); fill.anchorMax = Vector2.one; fill.offsetMin = fill.offsetMax = Vector2.zero;
            fill.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.1f, 0.7f, 0.95f);
            var slider = sliderRect.gameObject.AddComponent<UnityEngine.UI.Slider>(); slider.fillRect = fill; slider.interactable = false;
            var reset = Button(menu.transform, "ResetWorldHeat", "Khôi phục nhiệt thế giới", -170, font);
            var heatButton = Button(menu.transform, "ToggleHeat", "Bật / tắt nguồn nóng", -230, font);
            var coldButton = Button(menu.transform, "ToggleCold", "Bật / tắt nguồn lạnh", -290, font);
            EnvironmentAssetFiles.Reference(hud, "host", host); EnvironmentAssetFiles.Reference(hud, "probe", probe);
            EnvironmentAssetFiles.Reference(hud, "temperature", temperature); EnvironmentAssetFiles.Reference(hud, "activeNodes", nodes);
            EnvironmentAssetFiles.Reference(hud, "sources", sources); EnvironmentAssetFiles.Reference(hud, "status", status);
            EnvironmentAssetFiles.Reference(hud, "liquidFraction", slider); EnvironmentAssetFiles.Reference(hud, "resetWorld", reset);
            EnvironmentAssetFiles.Reference(hud, "heatEmitter", heat); EnvironmentAssetFiles.Reference(hud, "coldEmitter", cold);
            EnvironmentAssetFiles.Reference(hud, "toggleHeat", heatButton); EnvironmentAssetFiles.Reference(hud, "toggleCold", coldButton);
        }
        private static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor; rect.pivot = new Vector2(anchor.x, anchor.y); rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }
        public static void PatchOwnedCounterLayout()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != EnvironmentAssetFiles.Scene || EditorApplication.isPlaying) throw new System.InvalidOperationException("Open owned calibration scene in Edit Mode.");
            EnvironmentProbeHUD hud = null;
            foreach (var root in scene.GetRootGameObjects()) { var found = root.GetComponentInChildren<EnvironmentProbeHUD>(true); if (found != null) { if (hud != null) throw new System.InvalidOperationException("Multiple probe panels."); hud = found; } }
            if (hud == null) throw new System.InvalidOperationException("Probe panel missing.");
            var panel = hud.transform; var label = panel.Find("CountersLabel").GetComponent<UnityEngine.UI.Text>(); label.text = "Mẫu hoạt động:";
            label.rectTransform.sizeDelta = new Vector2(160, 30); label.rectTransform.anchoredPosition = new Vector2(-265, -136);
            var nodes = panel.Find("ActiveNodes").GetComponent<RectTransform>(); nodes.sizeDelta = new Vector2(70, 30); nodes.anchoredPosition = new Vector2(-185, -136);
            var source = panel.Find("Sources").GetComponent<RectTransform>(); source.sizeDelta = new Vector2(40, 30);
            var sourceLabel = panel.Find("SourcesLabel");
            if (sourceLabel == null) sourceLabel = Label(panel, "SourcesLabel", "Nguồn:", -136, new Vector2(100, 30), label.font, 18).transform;
            sourceLabel.GetComponent<RectTransform>().anchoredPosition = new Vector2(-55, -136);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        }
        private static UnityEngine.UI.Text Label(Transform parent, string name, string value, float y, Vector2 size, Font font, int fontSize)
        {
            var rect = Rect(parent, name, new Vector2(1, 1), new Vector2(-10, y), size); var text = rect.gameObject.AddComponent<UnityEngine.UI.Text>();
            text.text = value; text.font = font; text.fontSize = fontSize; text.color = Color.white; text.alignment = TextAnchor.UpperRight;
            text.raycastTarget = false; text.verticalOverflow = VerticalWrapMode.Overflow; return text;
        }
        private static UnityEngine.UI.Button Button(Transform parent, string name, string value, float y, Font font)
        {
            var rect = Rect(parent, name, Vector2.one * 0.5f, new Vector2(0, y), new Vector2(360, 45));
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = new Color(0.1f, 0.23f, 0.28f);
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
            var text = Label(rect, "Label", value, 0, new Vector2(345, 43), font, 21); text.alignment = TextAnchor.MiddleCenter;
            return button;
        }
    }
}
