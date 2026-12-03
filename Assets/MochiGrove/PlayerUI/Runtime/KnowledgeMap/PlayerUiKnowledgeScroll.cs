using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiKnowledgeScroll
    {
        private readonly ScrollRect scroll;
        internal RectTransform Content { get; }
        internal float Width { get; }

        internal PlayerUiKnowledgeScroll(Transform parent, string name, float x, float y, float width, float height)
        {
            Width = width;
            var viewport = PlayerUiLayout.Rect(parent, name, x, y, width, height);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            Content = PlayerUiLayout.Rect(viewport, "Rows", 0, 0, width, height);
            scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = Content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40;
        }

        internal void SetHeight(float height) => Content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
            Mathf.Max(scroll.viewport.rect.height, height));

        internal void SetText(TextMeshProUGUI label, string text)
        {
            if (label.text == text) return;
            label.text = text;
            float height = Mathf.Ceil(label.GetPreferredValues(text, Width - 20, 0).y) + 12;
            PlayerUiLayout.Place(label.rectTransform, 10, 0, Width - 20, height);
            SetHeight(height);
        }

        internal void Rewind()
        {
            scroll.StopMovement();
            Content.anchoredPosition = Vector2.zero;
        }
    }
}
