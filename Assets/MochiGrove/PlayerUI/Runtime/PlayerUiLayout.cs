using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiLayout
    {
        internal const float Width = 1672;
        internal const float Height = 941;
        internal readonly Color Pink = new Color32(255, 46, 179, 255);
        internal readonly Color Cyan = new Color32(36, 222, 247, 255);
        internal readonly Color Violet = new Color32(174, 90, 248, 255);
        internal readonly Color Edge = new Color32(152, 127, 168, 242);
        internal readonly Color Faint = new Color32(89, 66, 99, 200);
        internal readonly Color TextColor = new Color32(249, 239, 251, 255);
        internal readonly Color Muted = new Color32(203, 184, 213, 255);
        internal readonly Color Panel = new Color32(24, 15, 31, 216);
        internal readonly Color Cell = new Color32(36, 24, 46, 240);
        internal readonly RectTransform Root;
        internal readonly Camera Camera;
        private readonly Font _font;
        private readonly Texture _wordmark;
        private readonly RectTransform _tooltip;
        private readonly Text _tooltipTitle;
        private readonly Text _tooltipText;
        private readonly Image _tooltipIcon;
        private readonly Image _tooltipRule;
        private PlayerUiControl _tooltipOwner;
        internal Material MinimapMaterial { get; }
        private readonly Dictionary<string, Sprite> _icons = new Dictionary<string, Sprite>();

        internal PlayerUiLayout(RectTransform root, Camera camera, Font font, Texture wordmark)
        {
            Root = root;
            Camera = camera;
            _font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _wordmark = wordmark != null ? wordmark : Resources.Load<Texture2D>("PlayerUI/HeoDaDenWordmark");
            var minimapShader = Resources.Load<Shader>("PlayerUI/MinimapGrade");
            if (minimapShader != null) MinimapMaterial = new Material(minimapShader);
            _tooltip = Frame(root, "Tooltip", 0, 0, 326, 100, true).rectTransform;
            _tooltipIcon = Image(_tooltip, "Icon", 12, 8, 45, 45, Color.white);
            _tooltipTitle = Label(_tooltip, "Title", "", 67, 9, 246, 37, 19, bold: true);
            _tooltipRule = Image(_tooltip, "Divider", 13, 56, 300, 1, Edge);
            _tooltipText = Label(_tooltip, "TooltipText", "", 14, 65, 298, 57, 15, TextAnchor.UpperLeft, Muted);
            _tooltip.gameObject.SetActive(false);
        }

        internal static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            Place(rect, x, y, width, height);
            return rect;
        }

        internal static float ScrollSteps(float value) => Mathf.Abs(value) >= 100 ? value / 120 : Mathf.Clamp(value, -4, 4);

        internal static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = Vector2.up;
            rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        internal PlayerUiFrame Frame(Transform parent, string name, float x, float y, float w, float h,
            bool glow = false, float cut = 12)
        {
            var frame = Rect(parent, name, x, y, w, h).gameObject.AddComponent<PlayerUiFrame>();
            frame.raycastTarget = false;
            frame.Style(Panel, glow ? Color.Lerp(Edge, Pink, .38f) : Edge, glow ? PlayerUiFrame.WithAlpha(Pink, .56f) : Color.clear, cut);
            return frame;
        }

        internal Text Label(Transform parent, string name, string value, float x, float y, float w, float h,
            int size = 16, TextAnchor align = TextAnchor.MiddleLeft, Color tint = default, bool bold = false)
        {
            var text = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Text>();
            text.font = _font;
            text.fontSize = size;
            text.color = tint.a > 0 ? tint : TextColor;
            text.alignment = align;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        internal void Heading(Transform parent, string title, float x, float y, float width, int size = 16)
        {
            float height = Mathf.Max(25, size + 12);
            var slash = Image(parent, "Slash", x + 11, y + (height - 18) / 2, 2, 18, Pink);
            slash.rectTransform.pivot = new Vector2(.5f, .5f);
            slash.rectTransform.localEulerAngles = new Vector3(0, 0, -41);
            if (width > 24 && !string.IsNullOrEmpty(title))
                Label(parent, "Heading", title, x + 24, y, width - 24, height, size);
        }

        internal void Wordmark(Transform parent, float x, float y, float width = 218)
        {
            if (_wordmark != null)
            {
                var image = Raw(parent, "Wordmark", x, y, width, width * 43 / 213);
                image.texture = _wordmark;
                image.enabled = true;
            }
            else
                Label(parent, "Wordmark", "HeoDaDen", x, y, 218, 43, 32, bold: true);
        }

        internal PlayerUiControl Button(Transform parent, string name, string title, float x, float y, float w,
            float h, Action action, bool tab = false, bool picked = false)
        {
            var frame = Frame(parent, name, x, y, w, h);
            frame.raycastTarget = true;
            var button = frame.gameObject.AddComponent<PlayerUiControl>();
            button.Configure(frame, this, tab);
            button.Present(picked, Pink, null);
            button.onClick.AddListener(() => action());
            if (!string.IsNullOrEmpty(title))
                Label(frame.transform, "Label", title, 5, 0, w - 10, h, 16, TextAnchor.MiddleCenter);
            return button;
        }

        internal static Image Image(Transform parent, string name, float x, float y, float w, float h, Color tint)
        {
            var image = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = tint;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        internal static RawImage Raw(Transform parent, string name, float x, float y, float w, float h)
        {
            var image = Rect(parent, name, x, y, w, h).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.enabled = false;
            return image;
        }

        internal static void Line(Transform parent, float x, float y, float w, Color tint)
            => Image(parent, "Rule", x, y, w, 1, tint);

        internal Sprite Icon(string key)
        {
            if (!_icons.TryGetValue(key, out var icon))
            {
                icon = Resources.Load<Sprite>("PlayerUiArt/" + key);
                _icons.Add(key, icon);
            }
            return icon;
        }

        internal void ShowTooltip(PlayerUiControl owner, string content, Sprite icon, Vector2 screenPosition)
        {
            if (string.IsNullOrWhiteSpace(content)) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, screenPosition, Camera, out var local)) return;
            _tooltipOwner = owner;
            _tooltip.SetAsLastSibling();
            int breakAt = content.IndexOf('\n');
            _tooltipTitle.text = breakAt < 0 ? content : content.Substring(0, breakAt);
            _tooltipText.text = breakAt < 0 ? "" : content.Substring(breakAt + 1).Trim();
            _tooltipIcon.sprite = icon;
            _tooltipIcon.enabled = icon != null;
            var t = _tooltipTitle.rectTransform;
            Place(t, icon != null ? 67 : 14, 8, icon != null ? 245 : 298, 37);
            _tooltipRule.enabled = breakAt >= 0;
            float h = breakAt < 0 ? 55 : Mathf.Clamp(_tooltipText.preferredHeight + 78, 91, 201);
            _tooltipText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(0, h - 74));
            const float width = 326;
            const float margin = 8;
            float x = local.x - Root.rect.xMin;
            float y = Root.rect.yMax - local.y;
            float left = x + width + 16 <= Width - margin ? x + 16 : x - width - 16;
            float top = y + h + 18 <= Height - margin ? y + 18 : y - h - 18;
            Place(_tooltip, Mathf.Clamp(left, margin, Width - width - margin),
                Mathf.Clamp(top, 109, Height - h - margin), width, h);
            _tooltip.gameObject.SetActive(true);
        }

        internal void HideTooltip(PlayerUiControl owner = null)
        {
            if (owner != null && owner != _tooltipOwner) return;
            _tooltipOwner = null;
            _tooltip.gameObject.SetActive(false);
        }
    }
}
