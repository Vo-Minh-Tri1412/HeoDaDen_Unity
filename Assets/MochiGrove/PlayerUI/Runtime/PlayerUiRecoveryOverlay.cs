using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    /// <summary>
    /// Simple centred recovery overlay displayed while <see cref="PlayerUiState.Recovering"/> is true.
    /// Kept as a separate small component so a dedicated recovery activity can replace it later.
    /// </summary>
    internal sealed class PlayerUiRecoveryOverlay
    {
        private const float CardWidth = 460f;
        private const float CardHeight = 136f;
        private const float BarWidth = 380f;
        private const float BarHeight = 14f;

        private readonly RectTransform _root;
        private readonly RectTransform _fill;
        private readonly Text _percent;

        internal PlayerUiRecoveryOverlay(PlayerUiLayout ui, RectTransform parent)
        {
            _root = PlayerUiLayout.Rect(parent, "RecoveryOverlay", 0, 0, PlayerUiLayout.Width, PlayerUiLayout.Height);
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.pivot = new Vector2(.5f, .5f);
            _root.offsetMin = _root.offsetMax = Vector2.zero;

            var dim = _root.gameObject.AddComponent<Image>();
            dim.color = new Color32(10, 6, 16, 188);
            dim.raycastTarget = true;

            float cardX = (PlayerUiLayout.Width - CardWidth) * .5f;
            float cardY = (PlayerUiLayout.Height - CardHeight) * .5f;
            var card = ui.Frame(_root, "RecoveryCard", cardX, cardY, CardWidth, CardHeight, glow: true, cut: 14).rectTransform;
            ui.Label(card, "Title", "Time passes…", 20, 22, CardWidth - 40, 36, 24, TextAnchor.MiddleCenter, bold: true);

            float barX = (CardWidth - BarWidth) * .5f;
            var track = ui.Frame(card, "ProgressTrack", barX, 74, BarWidth, BarHeight, cut: BarHeight * .5f);
            track.Style(ui.Cell, ui.Faint, Color.clear, BarHeight * .5f);
            var fill = ui.Frame(track.transform, "ProgressFill", 0, 0, BarWidth, BarHeight, cut: BarHeight * .5f);
            fill.Style(ui.Pink, Color.Lerp(ui.Pink, Color.white, .45f), PlayerUiFrame.WithAlpha(ui.Pink, .5f), BarHeight * .5f);
            _fill = fill.rectTransform;

            _percent = ui.Label(card, "Percent", "0%", 20, 96, CardWidth - 40, 26, 15, TextAnchor.MiddleCenter, ui.Muted);
            _root.gameObject.SetActive(false);
        }

        internal void Render(bool recovering, float progress)
        {
            if (_root.gameObject.activeSelf != recovering)
                _root.gameObject.SetActive(recovering);
            if (!recovering) return;
            _root.SetAsLastSibling();
            float clamped = Mathf.Clamp01(progress);
            float width = clamped * BarWidth;
            _fill.gameObject.SetActive(width > 0.5f);
            if (!Mathf.Approximately(_fill.sizeDelta.x, width))
                _fill.sizeDelta = new Vector2(width, BarHeight);
            string label = $"{Mathf.RoundToInt(clamped * 100f)}%";
            if (_percent.text != label) _percent.text = label;
        }

        internal void Hide() => _root.gameObject.SetActive(false);
    }
}
