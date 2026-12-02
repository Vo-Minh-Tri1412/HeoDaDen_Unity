using System;
using MochiGrove.PlayerUI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MochiGrove.Shell.Runtime
{
    internal sealed class ShellView : IDisposable
    {
        private static readonly Color32 Background = new(22, 22, 25, 255);
        private readonly Texture2D titleArt, loadingArt;
        private readonly PlayerUiShellChrome chrome;
        private readonly RectTransform canvasRoot;
        private RectTransform page;
        private RectTransform body;
        private Selectable first;
        private readonly Canvas canvas;
        private ScrollRect scrollView;
        private GameObject previousSelection;

        // Shell rows are generated from settings, slots, binding parts and credits. Each screen shares this layout.
        internal ShellView(Transform owner, Font font, Texture2D titleArt, Texture2D loadingArt)
        {
            this.titleArt = titleArt;
            this.loadingArt = loadingArt;
            canvasRoot = Rect("Shell canvas", owner);
            canvas = canvasRoot.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasRoot.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            canvasRoot.gameObject.AddComponent<GraphicRaycaster>();
            chrome = new PlayerUiShellChrome(canvasRoot, font);
        }

        public void Dispose() => chrome.Dispose();

        internal void Clear()
        {
            if (page)
            {
                page.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(page.gameObject);
            }
            page = null;
            first = null;
            scrollView = null;
            previousSelection = null;
        }

        internal CanvasGroup Begin(string title, float width, float height, bool titleScreen = false,
            bool loading = false, bool scroll = false)
        {
            Clear();
            canvas.sortingOrder = loading ? 100 : 50;
            page = Rect("Shell screen", canvasRoot);
            Stretch(page);
            var group = page.gameObject.AddComponent<CanvasGroup>();
            var scrim = page.gameObject.AddComponent<Image>();
            scrim.color = titleScreen || loading ? Background : new Color32(15, 9, 21, 185);
            var art = titleScreen ? titleArt : loading ? loadingArt : null;
            if (titleScreen || loading)
            {
                var picture = Rect("Screen artwork", page);
                Stretch(picture);
                var image = picture.gameObject.AddComponent<RawImage>();
                image.texture = art;
                image.color = art ? Color.white : Background;
                image.raycastTarget = false;
                if (art)
                {
                    var fit = picture.gameObject.AddComponent<AspectRatioFitter>();
                    fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                    fit.aspectRatio = (float)art.width / art.height;
                }
            }

            var panel = Rect("Panel", page);
            panel.sizeDelta = new Vector2(width, height);
            if (titleScreen)
            {
                panel.anchorMin = panel.anchorMax = new Vector2(0, .5f);
                panel.pivot = new Vector2(0, .5f);
                panel.anchoredPosition = new Vector2(96, 0);
            }
            else if (loading) panel.anchoredPosition = new Vector2(0, -260);
            chrome.Panel(panel);
            Layout(panel, 24, 10);
            if (titleScreen)
            {
                var mark = Rect("HeoDaDen wordmark", panel);
                Size(mark, 78);
                const float markWidth = 320;
                var center = Rect("Wordmark alignment", mark);
                center.sizeDelta = new Vector2(markWidth, markWidth * 43 / 213);
                chrome.Wordmark(center, markWidth);
            }
            var heading = Label(panel, title, 37, 58, TextAlignmentOptions.Center);
            heading.characterSpacing = 2;
            var ornament = chrome.Diamond(heading.transform, 12).rectTransform;
            ornament.anchorMin = ornament.anchorMax = new Vector2(0, .5f);
            ornament.pivot = new Vector2(.5f, .5f);
            ornament.anchoredPosition = new Vector2(14, 0);
            body = Rect("Rows", panel);
            if (scroll)
            {
                body.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
                var scrollRect = body.gameObject.AddComponent<ScrollRect>();
                scrollView = scrollRect;
                var viewport = Rect("Viewport", body);
                Stretch(viewport);
                viewport.offsetMax = new Vector2(-25, 0);
                viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .01f);
                viewport.gameObject.AddComponent<RectMask2D>();
                var content = Rect("Scroll content", viewport);
                content.anchorMin = new Vector2(0, 1);
                content.anchorMax = Vector2.one;
                content.pivot = new Vector2(.5f, 1);
                content.sizeDelta = Vector2.zero;
                Layout(content, 3, 5);
                content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                scrollRect.viewport = viewport;
                scrollRect.content = content;
                scrollRect.horizontal = false;
                scrollRect.movementType = ScrollRect.MovementType.Clamped;
                scrollRect.scrollSensitivity = 40;
                var scrollbar = Rect("Scrollbar", body);
                scrollbar.anchorMin = new Vector2(1, 0);
                scrollbar.anchorMax = Vector2.one;
                scrollbar.pivot = new Vector2(1, .5f);
                scrollbar.sizeDelta = new Vector2(18, 0);
                chrome.Track(scrollbar);
                var handle = Rect("Thumb", scrollbar);
                Stretch(handle);
                var thumb = Solid(handle, chrome.Accent);
                var bar = scrollbar.gameObject.AddComponent<Scrollbar>();
                bar.direction = Scrollbar.Direction.BottomToTop;
                bar.handleRect = handle;
                bar.targetGraphic = thumb;
                scrollRect.verticalScrollbar = bar;
                body = content;
            }
            else
            {
                body.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
                Layout(body, 0, 8);
            }
            return group;
        }

        internal TMP_Text Text(string value, float height = 34, float size = 22) =>
            Label(body, value, size, height, TextAlignmentOptions.Left);

        internal TMP_Text Credit(string value)
        {
            var label = Label(body, value, 20, 0, TextAlignmentOptions.TopLeft);
            label.textWrappingMode = TextWrappingModes.Normal;
            return label;
        }

        internal Button AddButton(string text, Action clicked, bool enabled = true, Transform parent = null)
        {
            var rect = Rect("Button", parent ? parent : body);
            Size(rect, 45);
            var control = chrome.Button(rect);
            var label = Label(rect, text, 23, 0, TextAlignmentOptions.Center);
            label.overflowMode = TextOverflowModes.Ellipsis;
            Stretch((RectTransform)label.transform);
            control.interactable = enabled;
            control.onClick.AddListener(() => clicked());
            if (enabled && first == null) first = control;
            return control;
        }

        internal RectTransform Row()
        {
            var rect = Rect("Group", body);
            Size(rect, 47);
            var layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return rect;
        }

        internal Slider AddSlider(string title, float current, float min, float max, Action<float> changed)
        {
            var row = Row();
            var caption = Label(row, title, 23, 45, TextAlignmentOptions.MidlineLeft);
            caption.GetComponent<LayoutElement>().preferredWidth = 420;
            var rect = Rect("Slider", row);
            Size(rect, 42);
            rect.GetComponent<LayoutElement>().preferredWidth = 300;
            var track = Rect("Track", rect);
            Stretch(track);
            track.offsetMin = new Vector2(14, 18);
            track.offsetMax = new Vector2(-14, -18);
            chrome.Track(track);
            var handle = Rect("Handle", track);
            handle.sizeDelta = new Vector2(22, 28);
            var grip = Solid(handle, chrome.Accent);
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.handleRect = handle;
            slider.targetGraphic = grip;
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(current);
            slider.onValueChanged.AddListener(x => changed(x));
            if (first == null) first = slider;
            return slider;
        }

        internal void FocusFirst()
        {
            Canvas.ForceUpdateCanvases();
            if (EventSystem.current && first) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        internal void RevealKeyboardSelection()
        {
            if (!scrollView || !EventSystem.current) return;
            var selected = EventSystem.current.currentSelectedGameObject;
            if (selected == previousSelection) return;
            previousSelection = selected;
            if (!selected || !selected.transform.IsChildOf(scrollView.content)) return;
            var viewport = scrollView.viewport;
            var visible = viewport.rect;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, selected.transform);
            float overflow = scrollView.content.rect.height - visible.height;
            if (overflow <= 0) return;
            float shift = bounds.min.y < visible.yMin ? visible.yMin - bounds.min.y :
                bounds.max.y > visible.yMax ? visible.yMax - bounds.max.y : 0;
            if (shift != 0)
                scrollView.verticalNormalizedPosition = Mathf.Clamp01(scrollView.verticalNormalizedPosition - shift / overflow);
        }

        private TMP_Text Label(Transform parent, string value, float size, float height, TextAlignmentOptions alignment)
        {
            var label = chrome.Label(parent, value, Mathf.RoundToInt(size * GameSettingsStore.Current.textScale));
            var rect = label.rectTransform;
            if (height > 0) Size(rect, height);
            label.alignment = alignment;
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        private static Image Solid(RectTransform rect, Color tint)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = tint;
            return image;
        }

        private static RectTransform Rect(string name, Transform owner)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(owner, false);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Size(RectTransform rect, float height) =>
            rect.gameObject.AddComponent<LayoutElement>().preferredHeight = height;

        private static void Layout(RectTransform rect, int padding, float space)
        {
            var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = space;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperCenter;
        }
    }
}
