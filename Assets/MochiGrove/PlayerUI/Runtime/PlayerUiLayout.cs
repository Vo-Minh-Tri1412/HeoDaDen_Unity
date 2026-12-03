using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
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
        private readonly TMP_FontAsset _font;
        private readonly TMP_FontAsset _fallbackFont;
        private readonly HashSet<Sprite> _generatedIcons = new();
        private readonly CanvasGroup _tooltipGroup;
        private bool _tooltipVisible;
        internal Action<string> PlayCue;
        internal PlayerUiActionBindings Input;
        private float _nextHoverCue;

        internal void HoverCue()
        {
            if (Time.unscaledTime < _nextHoverCue) return;
            _nextHoverCue = Time.unscaledTime + .045f;
            PlayCue?.Invoke("ui.hover");
        }
        private readonly Texture _wordmark;
        private readonly RectTransform _tooltip;
        private readonly TextMeshProUGUI _tooltipTitle;
        private readonly TextMeshProUGUI _tooltipText;
        private readonly Image _tooltipIcon;
        private readonly Image _tooltipRule;
        private PlayerUiControl _tooltipOwner;
        internal Sprite WhiteSprite { get; }
        internal Sprite RingSprite { get; }
        internal Sprite VignetteSprite { get; }
        private readonly List<Texture2D> _generatedTextures = new();
        internal Material MinimapMaterial { get; }
        private readonly Dictionary<string, Sprite> _icons = new Dictionary<string, Sprite>();

        internal PlayerUiLayout(RectTransform root, Camera camera, Font font, Texture wordmark, Texture2D[] approvedIcons)
        {
            Root = root;
            WhiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width,
                Texture2D.whiteTexture.height), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            _generatedIcons.Add(WhiteSprite);
            RingSprite = GradientSprite(64, radius => Mathf.Clamp01((.068f - Mathf.Abs(radius - .42f)) * 64));
            VignetteSprite = GradientSprite(96, radius => Mathf.SmoothStep(0, 1, (radius - .24f) / .45f));
            Camera = camera;
            var legacy = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _font = TMP_FontAsset.CreateFontAsset(font ? font : legacy, 48, 9, GlyphRenderMode.SDFAA, 1024, 1024);
            if (font && font != legacy)
            {
                _fallbackFont = TMP_FontAsset.CreateFontAsset(legacy, 48, 9, GlyphRenderMode.SDFAA, 1024, 1024);
                _font.fallbackFontAssetTable = new List<TMP_FontAsset> { _fallbackFont };
            }
            if (approvedIcons != null)
                foreach (var texture in approvedIcons)
                {
                    if (!texture) continue;
                    var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f);
                    _icons[texture.name] = sprite;
                    _generatedIcons.Add(sprite);
                }
            _wordmark = wordmark != null ? wordmark : Resources.Load<Texture2D>("PlayerUI/HeoDaDenWordmark");
            var minimapShader = Resources.Load<Shader>("PlayerUI/MinimapGrade");
            if (minimapShader != null) MinimapMaterial = new Material(minimapShader);
            _tooltip = Frame(root, "Tooltip", 0, 0, 326, 100, true).rectTransform;
            _tooltipIcon = Image(_tooltip, "Icon", 12, 8, 45, 45, Color.white);
            _tooltipTitle = Label(_tooltip, "Title", "", 67, 9, 246, 37, 19, bold: true);
            _tooltipRule = Image(_tooltip, "Divider", 13, 56, 300, 1, Edge);
            _tooltipText = Label(_tooltip, "TooltipText", "", 14, 65, 298, 57, 15, TextAnchor.UpperLeft, Muted);
            _tooltipGroup = _tooltip.gameObject.AddComponent<CanvasGroup>();
            _tooltipGroup.alpha = 0;
            _tooltipGroup.blocksRaycasts = false;
            _tooltip.gameObject.SetActive(false);
        }

        private Sprite GradientSprite(int size, Func<float, float> opacity)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var offset = new Vector2((x + .5f) / size - .5f, (y + .5f) / size - .5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * opacity(offset.magnitude)));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            _generatedTextures.Add(texture);
            _generatedIcons.Add(sprite);
            return sprite;
        }

        internal static RectTransform Dock(Transform parent, string name, Vector2 anchor, Vector2 offset,
            float width, float height)
        {
            var root = Rect(parent, name, 0, 0, width, height);
            root.anchorMin = root.anchorMax = root.pivot = anchor;
            root.anchoredPosition = offset;
            return root;
        }

        internal static void Stretch(RectTransform root)
        {
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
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

        internal TextMeshProUGUI Label(Transform parent, string name, string value, float x, float y, float w, float h,
            int size = 16, TextAnchor align = TextAnchor.MiddleLeft, Color tint = default, bool bold = false)
        {
            var text = Rect(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = _font;
            text.fontSize = size;
            text.color = tint.a > 0 ? tint : TextColor;
            text.alignment = align switch
            {
                TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
                TextAnchor.UpperCenter => TextAlignmentOptions.Top,
                TextAnchor.UpperRight => TextAlignmentOptions.TopRight,
                TextAnchor.MiddleCenter => TextAlignmentOptions.Midline,
                TextAnchor.MiddleRight => TextAlignmentOptions.MidlineRight,
                TextAnchor.LowerLeft => TextAlignmentOptions.BottomLeft,
                TextAnchor.LowerCenter => TextAlignmentOptions.Bottom,
                TextAnchor.LowerRight => TextAlignmentOptions.BottomRight,
                _ => TextAlignmentOptions.MidlineLeft
            };
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.richText = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Truncate;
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
                Label(parent, "Heading", title, x + 24, y, width - 24, height, size).characterSpacing = 8;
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
            button.onClick.AddListener(() =>
            {
                PlayCue?.Invoke("ui.click");
                action();
            });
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
            _tooltipVisible = true;
            _tooltip.gameObject.SetActive(true);
        }

        internal void HideTooltip(PlayerUiControl owner = null)
        {
            if (owner != null && owner != _tooltipOwner) return;
            _tooltipOwner = null;
            _tooltipVisible = false;
        }

        internal void Tick(float dt)
        {
            _tooltipGroup.alpha = Mathf.MoveTowards(_tooltipGroup.alpha, _tooltipVisible ? 1 : 0, dt / .1f);
            if (!_tooltipVisible && _tooltipGroup.alpha == 0 && _tooltip.gameObject.activeSelf)
                _tooltip.gameObject.SetActive(false);
        }

        internal void Dispose()
        {
            UnityEngine.Object.Destroy(MinimapMaterial);
            foreach (var sprite in _generatedIcons) UnityEngine.Object.Destroy(sprite);
            foreach (var texture in _generatedTextures) UnityEngine.Object.Destroy(texture);
            DestroyFont(_font);
            DestroyFont(_fallbackFont);
        }

        private static void DestroyFont(TMP_FontAsset font)
        {
            if (font == null) return;
            foreach (var atlas in font.atlasTextures) UnityEngine.Object.Destroy(atlas);
            UnityEngine.Object.Destroy(font.material);
            UnityEngine.Object.Destroy(font);
        }
    }
}
