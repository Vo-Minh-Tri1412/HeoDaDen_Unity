using TMPro;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiSlot
    {
        private readonly PlayerUiLayout _ui;
        private readonly Image _icon;
        private readonly TextMeshProUGUI _quantity;
        private readonly TextMeshProUGUI _description;
        private readonly Image _cooldownShade;
        private readonly TextMeshProUGUI _cooldown;
        private readonly string _fallbackDescription;
        private float _cooldownSeconds, _cooldownMaximum, _lastCooldown;
        private bool _animateCooldown;
        internal PlayerUiControl Button { get; }

        internal PlayerUiSlot(PlayerUiLayout ui, Transform parent, string name, float x, float y,
            float width, float height, Action action, string key = null, string description = null)
        {
            _ui = ui;
            _fallbackDescription = description;
            Button = ui.Button(parent, name, null, x, y, width, height, action);
            Button.LiftWhenPicked = name.StartsWith("Hotbar", StringComparison.Ordinal);
            var root = Button.transform;
            float bottom = description == null ? 6 : 26;
            _icon = PlayerUiLayout.Image(root, "Icon", 6, 7, width - 12, height - 7 - bottom, Color.white);
            _icon.enabled = false;
            _cooldownShade = PlayerUiLayout.Image(root, "CooldownShade", 2, 2, width - 4, height - 4, new Color(0, 0, 0, .72f));
            _cooldownShade.sprite = ui.WhiteSprite;
            _cooldownShade.type = Image.Type.Filled;
            _cooldownShade.fillMethod = Image.FillMethod.Radial360;
            _cooldownShade.fillClockwise = false;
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
            _animateCooldown = Button.LiftWhenPicked;
            float remaining = value?.CooldownRemaining ?? 0;
            _cooldownSeconds = remaining;
            _cooldownMaximum = value?.CooldownFraction > 0 ? remaining / value.CooldownFraction : 0;
            DrawCooldown();
            Button.interactable = interactable;
            string tooltip = value == null ? _fallbackDescription : string.Join("\n", value.Name, value.Category,
                value.Description, value.DisabledReason).TrimEnd();
            Button.Present(selected || value?.Selected == true, value?.Accent ?? _ui.Pink, tooltip, _icon.sprite);
        }

        internal void Tick(float dt, bool simulationRunning)
        {
            if (!_animateCooldown || !simulationRunning || _cooldownSeconds <= 0) return;
            _cooldownSeconds = Mathf.Max(0, _cooldownSeconds - dt);
            DrawCooldown();
        }

        private void DrawCooldown()
        {
            float fraction = _cooldownMaximum > 0 ? Mathf.Clamp01(_cooldownSeconds / _cooldownMaximum) : 0;
            _cooldownShade.enabled = fraction > 0;
            _cooldownShade.fillAmount = fraction;
            float shown = Mathf.Ceil(_cooldownSeconds * 10) * .1f;
            if (_lastCooldown == shown) return;
            _lastCooldown = shown;
            if (shown > 0) _cooldown.SetText("{0:1}", shown);
            else _cooldown.text = "";
        }
    }
}
