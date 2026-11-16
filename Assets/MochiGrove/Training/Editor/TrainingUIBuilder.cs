using MochiGrove.Training.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
namespace MochiGrove.Training.Editor
{
    public static class TrainingUIBuilder
    {
        public static TrainingHUD Build()
        {
            var root = new GameObject("TrainingHUD", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>(); scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            var hud = root.AddComponent<TrainingHUD>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var status = Label(root.transform, "Status", "Luyện tập tự do", new Vector2(0, 1), new Vector2(24, -20), new Vector2(1100, 40), font, 24, TextAnchor.UpperLeft);
            var mana = Label(root.transform, "Mana", "Ma lực", new Vector2(0, 1), new Vector2(24, -65), new Vector2(500, 35), font, 22, TextAnchor.UpperLeft);
            var stats = Label(root.transform, "Statistics", "", new Vector2(0, 1), new Vector2(24, -105), new Vector2(1000, 35), font, 20, TextAnchor.UpperLeft);
            Label(root.transform, "Controls", "WASD: di chuyển  •  Shift: chạy  •  Space: nhảy  •  LMB: cận chiến\nGiữ RMB để ngắm, giữ Q và di chuột để vẽ, thả Q để thi triển  •  Esc: menu / hủy khi tải",
                new Vector2(0, 0), new Vector2(24, 90), new Vector2(1700, 80), font, 20, TextAnchor.UpperLeft);
            Label(root.transform, "Crosshair", "+", Vector2.one * 0.5f, Vector2.zero, new Vector2(40, 40), font, 28, TextAnchor.MiddleCenter);
            var timer = Label(root.transform, "DrawTimer", "", new Vector2(0.5f, 0.2f), Vector2.zero, new Vector2(500, 45), font, 24, TextAnchor.MiddleCenter);
            var cursor = Rect(root.transform, "VirtualDrawingCursor", Vector2.one * 0.5f, Vector2.zero, new Vector2(12, 12));
            cursor.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.2f, 1, 1); cursor.localRotation = Quaternion.Euler(0, 0, 45);
            var healthRoot = Rect(root.transform, "DummyHealth", new Vector2(0.5f, 1), new Vector2(0, -25), new Vector2(300, 18));
            healthRoot.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.1f, 0.12f, 0.14f, 0.9f);
            var fill = Rect(healthRoot, "Fill", Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            Stretch(fill); fill.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.3f, 0.9f, 0.55f);
            var health = healthRoot.gameObject.AddComponent<UnityEngine.UI.Slider>(); health.fillRect = fill; health.minValue = 0; health.maxValue = 1;
            health.value = 1; health.interactable = false; health.transition = UnityEngine.UI.Selectable.Transition.None;
            var menu = Panel(root.transform, "PauseMenu");
            Label(menu.transform, "Title", "SÂN TẬP", new Vector2(0.5f, 0.7f), Vector2.zero, new Vector2(600, 60), font, 36, TextAnchor.MiddleCenter);
            var resume = Button(menu.transform, "Resume", "Tiếp tục", 70, font);
            var reset = Button(menu.transform, "Reset", "Đặt lại sân tập", 0, font);
            var exit = Button(menu.transform, "Exit", "Thoát sân tập", -70, font);
            var lobby = Panel(root.transform, "Lobby");
            Label(lobby.transform, "Title", "SÂN TẬP ĐỒNG CỎ", new Vector2(0.5f, 0.65f), Vector2.zero, new Vector2(900, 70), font, 36, TextAnchor.MiddleCenter);
            Label(lobby.transform, "Description", "Cận chiến và phép băng vẽ quỹ đạo\nLuyện tự do tại nhà và khoảng sân trên đảo", new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(1100, 80), font, 24, TextAnchor.MiddleCenter);
            var start = Button(lobby.transform, "Start", "Bắt đầu luyện tập", -80, font);
            var loading = Panel(root.transform, "Loading");
            Label(loading.transform, "Text", "Đang chuẩn bị sân tập...\nEsc để hủy", Vector2.one * 0.5f, Vector2.zero, new Vector2(800, 100), font, 28, TextAnchor.MiddleCenter);
            var system = new GameObject("TrainingEventSystem", typeof(EventSystem));
            var module = system.AddComponent<InputSystemUIInputModule>(); module.enabled = false;
            TrainingAuthoring.Reference(hud, "status", status); TrainingAuthoring.Reference(hud, "mana", mana);
            TrainingAuthoring.Reference(hud, "statistics", stats); TrainingAuthoring.Reference(hud, "timer", timer);
            TrainingAuthoring.Reference(hud, "drawingCursor", cursor); TrainingAuthoring.Reference(hud, "targetHealth", health);
            TrainingAuthoring.Reference(hud, "menu", menu); TrainingAuthoring.Reference(hud, "lobby", lobby); TrainingAuthoring.Reference(hud, "loading", loading);
            TrainingAuthoring.Reference(hud, "start", start); TrainingAuthoring.Reference(hud, "resume", resume);
            TrainingAuthoring.Reference(hud, "reset", reset); TrainingAuthoring.Reference(hud, "exit", exit); TrainingAuthoring.Reference(hud, "uiInput", module);
            menu.SetActive(false); lobby.SetActive(false); timer.gameObject.SetActive(false); cursor.gameObject.SetActive(false);
            return hud;
        }
        private static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)); var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor; rect.pivot = new Vector2(anchor.x, anchor.y == 1 ? 1 : 0.5f);
            rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }
        private static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static UnityEngine.UI.Text Label(Transform parent, string name, string value, Vector2 anchor, Vector2 position, Vector2 size, Font font, int fontSize, TextAnchor alignment)
        {
            var text = Rect(parent, name, anchor, position, size).gameObject.AddComponent<UnityEngine.UI.Text>();
            text.font = font; text.fontSize = fontSize; text.alignment = alignment; text.color = Color.white; text.text = value;
            text.raycastTarget = false; text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }
        private static GameObject Panel(Transform parent, string name)
        {
            var rect = Rect(parent, name, Vector2.one * 0.5f, Vector2.zero, Vector2.zero); Stretch(rect);
            rect.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.025f, 0.045f, 0.065f, 0.94f); return rect.gameObject;
        }
        private static UnityEngine.UI.Button Button(Transform parent, string name, string title, float y, Font font)
        {
            var rect = Rect(parent, name, Vector2.one * 0.5f, new Vector2(0, y), new Vector2(360, 55));
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = new Color(0.12f, 0.25f, 0.3f);
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
            var text = Label(rect, "Label", title, Vector2.one * 0.5f, Vector2.zero, new Vector2(350, 50), font, 24, TextAnchor.MiddleCenter);
            text.rectTransform.pivot = Vector2.one * 0.5f; return button;
        }
    }
}
