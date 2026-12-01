using MochiGrove.Rpg.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.Rpg.Editor
{
    internal static class RpgUiAuthoring
    {
        private static readonly Color Ink = new Color(0.055f, 0.10f, 0.085f, 0.98f);
        private static readonly Color Paper = new Color(0.97f, 0.91f, 0.78f);
        private static readonly Color Surface = new Color(0.14f, 0.23f, 0.18f);
        private static Font Font => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        internal static void Build(RpgEntry entry)
        {
            var root = new GameObject("RPG HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            var panel = Rect(root.transform, "Túi đồ", new Vector2(.5f, .5f), Vector2.zero, new Vector2(660, 550));
            panel.gameObject.AddComponent<Image>().color = Ink;
            Label(panel, "Title", "Túi đồ", 42, new Vector2(-143, 217), new Vector2(300, 65));
            var summary = Label(panel, "Capacity", "Túi trống", 21, new Vector2(146, 215), new Vector2(240, 47));
            Label(panel, "Subtitle", "VẬT PHẨM MANG THEO", 15, new Vector2(-115, 173), new Vector2(350, 38));
            var scrollRect = Rect(panel, "Items", new Vector2(.5f, .5f), new Vector2(0, -8), new Vector2(592, 326));
            var viewport = Rect(scrollRect, "Viewport", new Vector2(.5f, .5f), Vector2.zero, scrollRect.sizeDelta);
            viewport.gameObject.AddComponent<Image>().color = Ink;
            viewport.gameObject.AddComponent<RectMask2D>();
            var rows = Rect(viewport, "Rows", new Vector2(.5f, 1), Vector2.zero, new Vector2(592, 0));
            rows.pivot = new Vector2(.5f, 1);
            var layout = rows.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8;
            layout.childControlHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            rows.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = rows; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var retry = Button(panel, "Retry", "Thử lưu lại", -191);
            var exit = Button(panel, "Quit", "Thoát game", 0);
            var close = Button(panel, "Close", "Đóng · I", 191);
            // Status stays readable above the modal backdrop.
            var status = Label(root.transform, "Save status", "Đang đọc hồ sơ…", 19, Vector2.zero, new Vector2(730, 52));
            status.rectTransform.anchorMin = status.rectTransform.anchorMax = new Vector2(.5f, 1);
            status.rectTransform.anchoredPosition = new Vector2(0, -34);
            status.alignment = TextAnchor.MiddleCenter;
            status.gameObject.AddComponent<Outline>().effectColor = Color.black;
            var prompt = Label(root.transform, "Interaction", "Đang tải nhà ở đồng cỏ…", 22, Vector2.zero, new Vector2(470, 50));
            prompt.rectTransform.anchorMin = prompt.rectTransform.anchorMax = new Vector2(.5f, 0);
            prompt.rectTransform.anchoredPosition = new Vector2(0, 55);
            prompt.alignment = TextAnchor.MiddleCenter;
            prompt.gameObject.AddComponent<Outline>().effectColor = Color.black;
            var presenter = panel.gameObject.AddComponent<InventoryPresenter>();
            var prefab = CreateRow();
            RpgMeadowBuilder.Set(presenter, s =>
            {
                RpgMeadowBuilder.Ref(s, "rowsRoot", rows); RpgMeadowBuilder.Ref(s, "summary", summary);
                RpgMeadowBuilder.Ref(s, "rowPrefab", prefab);
            });
            RpgMeadowBuilder.Set(entry, s =>
            {
                RpgMeadowBuilder.Ref(s, "inventory", presenter); RpgMeadowBuilder.Ref(s, "prompt", prompt);
                RpgMeadowBuilder.Ref(s, "saveStatus", status); RpgMeadowBuilder.Ref(s, "close", close);
                RpgMeadowBuilder.Ref(s, "retry", retry); RpgMeadowBuilder.Ref(s, "quit", exit);
            });
            panel.gameObject.SetActive(false);
        }

        private static InventoryRow CreateRow()
        {
            var root = Rect(null, "InventoryRow", new Vector2(.5f, .5f), Vector2.zero, new Vector2(592, 87));
            root.gameObject.AddComponent<Image>().color = Surface;
            var icon = Rect(root, "Icon", new Vector2(.5f, .5f), new Vector2(-245, 0), new Vector2(54, 54)).gameObject.AddComponent<Image>();
            icon.preserveAspect = true; icon.raycastTarget = false;
            var title = Label(root, "Name and quantity", "", 24, new Vector2(23, 17), new Vector2(437, 32));
            var detail = Label(root, "Description", "", 17, new Vector2(23, -16), new Vector2(437, 38));
            var row = root.gameObject.AddComponent<InventoryRow>();
            RpgMeadowBuilder.Set(row, s =>
            {
                RpgMeadowBuilder.Ref(s, "icon", icon); RpgMeadowBuilder.Ref(s, "nameAndCount", title);
                RpgMeadowBuilder.Ref(s, "description", detail);
            });
            var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, RpgMeadowBuilder.Root + "/Prefabs/InventoryRow.prefab");
            Object.DestroyImmediate(root.gameObject);
            return prefab.GetComponent<InventoryRow>();
        }

        private static Button Button(Transform parent, string name, string caption, float x)
        {
            var rect = Rect(parent, name, new Vector2(.5f, .5f), new Vector2(x, -216), new Vector2(171, 47));
            var image = rect.gameObject.AddComponent<Image>(); image.color = Surface;
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            Label(rect, "Label", caption, 19, Vector2.zero, rect.sizeDelta).alignment = TextAnchor.MiddleCenter;
            return button;
        }

        private static Text Label(Transform parent, string name, string content, int size, Vector2 position, Vector2 dimensions)
        {
            var rect = Rect(parent, name, new Vector2(.5f, .5f), position, dimensions);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = Font; text.fontSize = size; text.text = content; text.color = Paper;
            text.alignment = TextAnchor.MiddleLeft; text.raycastTarget = false;
            return text;
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position; rect.sizeDelta = size;
            return rect;
        }
    }
}
