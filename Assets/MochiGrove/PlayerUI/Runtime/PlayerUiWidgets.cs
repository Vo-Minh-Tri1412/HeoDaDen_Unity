using System;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiBar
    {
        private readonly Text _value;
        private readonly RectTransform _root;
        private readonly RectTransform _fill;
        private readonly float _width;
        private readonly float _height;

        internal PlayerUiBar(PlayerUiLayout ui, Transform parent, string name, string icon, string glyph,
            float x, float y, float width, float height, Color accent, bool standalone = true)
        {
            var root = standalone
                ? ui.Frame(parent, name, x, y, width, height, cut: height * .33f).rectTransform
                : PlayerUiLayout.Rect(parent, name, x, y, width, height);
            _root = root;
            float inset = height + 8;
            var sprite = ui.Icon(icon);
            if (sprite != null)
                PlayerUiLayout.Image(root, "Icon", 10, 4, height - 8, height - 8, Color.white).sprite = sprite;
            else
                ui.Label(root, "Icon", glyph, 8, 0, height - 8, height, 23, TextAnchor.MiddleCenter, accent);
            int font = height >= 46 ? 17 : 15;
            ui.Label(root, "Name", name, inset, 1, width - inset - 15, height * .51f, font);
            _value = ui.Label(root, "Value", "", inset, 1, width - inset - 13, height * .51f, font,
                TextAnchor.MiddleRight);
            _width = width - inset - 15;
            _height = Mathf.Clamp(height * .22f, 8, 12);
            float barY = height * .59f;
            var track = ui.Frame(root, "Track", inset, barY, _width, _height, cut: _height * .5f);
            track.Style(ui.Cell, ui.Faint, Color.clear, _height * .5f);
            var fill = ui.Frame(track.transform, "Fill", 0, 0, _width, _height, cut: _height * .5f);
            fill.Style(accent, Color.Lerp(accent, Color.white, .51f), PlayerUiFrame.WithAlpha(accent, .55f), _height * .5f);
            _fill = fill.rectTransform;
        }

        internal void SetVisible(bool visible) => _root.gameObject.SetActive(visible);

        internal void Render(string value, float fraction)
        {
            if (_value.text != value) _value.text = value;
            float width = Mathf.Clamp01(fraction) * _width;
            _fill.gameObject.SetActive(width > 0);
            if (!Mathf.Approximately(_fill.sizeDelta.x, width))
                _fill.sizeDelta = new Vector2(width, _height);
        }
    }

    internal sealed class PlayerUiSlot
    {
        private readonly PlayerUiLayout _ui;
        private readonly Image _icon;
        private readonly Text _quantity;
        private readonly Text _description;
        private readonly Image _cooldownShade;
        private readonly Text _cooldown;
        private readonly string _fallbackDescription;
        internal PlayerUiControl Button { get; }

        internal PlayerUiSlot(PlayerUiLayout ui, Transform parent, string name, float x, float y,
            float width, float height, Action action, string key = null, string description = null)
        {
            _ui = ui;
            _fallbackDescription = description;
            Button = ui.Button(parent, name, null, x, y, width, height, action);
            var root = Button.transform;
            float bottom = description == null ? 6 : 26;
            _icon = PlayerUiLayout.Image(root, "Icon", 6, 7, width - 12, height - 7 - bottom, Color.white);
            _icon.enabled = false;
            _cooldownShade = PlayerUiLayout.Image(root, "CooldownShade", 2, 2, width - 4, height - 4, new Color(0, 0, 0, .72f));
            _cooldownShade.rectTransform.pivot = new Vector2(0, 0);
            _cooldownShade.rectTransform.anchoredPosition = new Vector2(2, -height + 2);
            _cooldownShade.enabled = false;
            _cooldown = ui.Label(root, "Cooldown", "", 0, 0, width, height, 20, TextAnchor.MiddleCenter, bold: true);
            _quantity = ui.Label(root, "Quantity", "", 1, height - 26, width - 6, 24, 17, TextAnchor.MiddleRight);
            if (description != null)
                _description = ui.Label(root, "Name", description, 3, height - 29, width - 6, 28, 13, TextAnchor.MiddleCenter);
            if (key == null) return;
            var cap = ui.Frame(root, "Keycap", -2, -5, 28, 25, cut: 5);
            ui.Label(cap.transform, "Key", key, 0, 0, 28, 25, 18, TextAnchor.MiddleCenter);
        }

        internal void Render(PlayerUiEntry value, bool selected = false, bool interactable = true, Sprite emptyIcon = null)
        {
            _icon.sprite = value?.Icon != null ? value.Icon : emptyIcon;
            _icon.enabled = _icon.sprite != null;
            _quantity.text = value != null && value.Quantity > 1 ? value.Quantity.ToString() : "";
            if (_description != null)
                _description.text = _fallbackDescription;
            float fraction = value != null && value.CooldownRemaining > 0 ? Mathf.Clamp01(value.CooldownFraction) : 0;
            _cooldownShade.enabled = fraction > 0;
            _cooldownShade.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                (((RectTransform)Button.transform).rect.height - 4) * fraction);
            _cooldown.text = value != null && value.CooldownRemaining > 0 ? value.CooldownRemaining.ToString("0.0") : "";
            Button.interactable = interactable;
            string tooltip = value == null ? _fallbackDescription : string.Join("\n", value.Name, value.Category,
                value.Description, value.DisabledReason).TrimEnd();
            Button.Present(selected || value?.Selected == true, value?.Accent ?? _ui.Pink, tooltip, _icon.sprite);
        }
    }
}
