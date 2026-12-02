using System;
using TMPro;
using UnityEngine;

namespace MochiGrove.PlayerUI
{
    /// <summary>Gives Shell access to the PlayerUI controls and palette without changing the HUD's API.</summary>
    public sealed class PlayerUiShellChrome : IDisposable
    {
        private readonly PlayerUiLayout layout;

        public PlayerUiShellChrome(RectTransform root, Font font) => layout = new PlayerUiLayout(root, null, font, null, null);

        public Color Accent => layout.Pink;

        public TMP_Text Label(Transform parent, string text, int size) =>
            layout.Label(parent, "Text", text, 0, 0, 0, 0, size);

        public void Panel(RectTransform rect)
        {
            var frame = AddFrame(rect);
            frame.raycastTarget = false;
            frame.Style(layout.Panel, Color.Lerp(layout.Edge, layout.Pink, .38f),
                PlayerUiFrame.WithAlpha(layout.Pink, .56f), 16);
        }

        public void Track(RectTransform rect)
        {
            var frame = AddFrame(rect);
            frame.raycastTarget = false;
            frame.Style(layout.Cell, layout.Faint, Color.clear, 4);
        }

        public PlayerUiControl Button(RectTransform rect)
        {
            var frame = AddFrame(rect);
            var control = rect.gameObject.AddComponent<PlayerUiControl>();
            control.Configure(frame, layout, false);
            return control;
        }

        public PlayerUiGlyph Diamond(Transform parent, float size)
        {
            var glyph = PlayerUiGlyph.Create(parent, "Diamond", 0, 0, size, size, PlayerUiGlyph.Shape.Diamond, layout.Pink);
            if (!glyph.TryGetComponent<CanvasRenderer>(out _)) glyph.gameObject.AddComponent<CanvasRenderer>();
            return glyph;
        }

        public void Wordmark(Transform parent, float width) => layout.Wordmark(parent, 0, 0, width);

        public void Dispose() => layout.Dispose();

        private static PlayerUiFrame AddFrame(RectTransform rect)
        {
            if (!rect.TryGetComponent<CanvasRenderer>(out _)) rect.gameObject.AddComponent<CanvasRenderer>();
            return rect.gameObject.AddComponent<PlayerUiFrame>();
        }
    }
}
