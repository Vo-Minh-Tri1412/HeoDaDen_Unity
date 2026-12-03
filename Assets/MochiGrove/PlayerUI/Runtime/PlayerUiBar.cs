using TMPro;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiBar
    {
        private readonly TextMeshProUGUI _value;
        private readonly RectTransform _root;
        private readonly RectTransform _fill;
        private readonly float _width;
        private readonly float _height;
        private readonly RectTransform _trail;
        private float _shown, _target, _from, _elapsed, _trailFrom, _trailElapsed;
        private bool _initialized;
        private string _format;
        private float _maximum;

        internal PlayerUiBar(PlayerUiLayout ui, Transform parent, string name, string icon, string glyph,
            float x, float y, float width, float height, Color accent, bool standalone = true, bool damageTrail = false)
        {
            var root = standalone
                ? ui.Frame(parent, name, x, y, width, height, cut: height * .33f).rectTransform
                : PlayerUiLayout.Rect(parent, name, x, y, width, height);
            _root = root;
            bool hasIcon = !string.IsNullOrEmpty(icon) || !string.IsNullOrEmpty(glyph);
            float inset = hasIcon ? height + 8 : 12;
            if (hasIcon)
            {
                var sprite = ui.Icon(icon);
                if (sprite != null)
                    PlayerUiLayout.Image(root, "Icon", 10, 4, height - 8, height - 8, Color.white).sprite = sprite;
                else
                    ui.Label(root, "Icon", glyph, 8, 0, height - 8, height, 23, TextAnchor.MiddleCenter, accent);
            }
            int font = height >= 46 ? 17 : 15;
            ui.Label(root, "Name", name, inset, 1, width - inset - 15, height * .51f, font);
            _value = ui.Label(root, "Value", "", inset, 1, width - inset - 13, height * .51f, font,
                TextAnchor.MiddleRight);
            _width = width - inset - 15;
            _height = Mathf.Clamp(height * .22f, 8, 12);
            float barY = height * .59f;
            var track = ui.Frame(root, "Track", inset, barY, _width, _height, cut: _height * .5f);
            track.Style(ui.Cell, ui.Faint, Color.clear, _height * .5f);
            if (damageTrail)
            {
                var trail = ui.Frame(track.transform, "DamageTrail", 0, 0, _width, _height, cut: _height * .5f);
                trail.Style(PlayerUiFrame.WithAlpha(Color.Lerp(accent, ui.TextColor, .62f), .8f), ui.Edge, Color.clear, _height * .5f);
                _trail = trail.rectTransform;
                _trail.gameObject.SetActive(false);
            }
            var fill = ui.Frame(track.transform, "Fill", 0, 0, _width, _height, cut: _height * .5f);
            fill.Style(accent, Color.Lerp(accent, Color.white, .51f), PlayerUiFrame.WithAlpha(accent, .55f), _height * .5f);
            _fill = fill.rectTransform;
        }

        internal void SetVisible(bool visible) => _root.gameObject.SetActive(visible);

        internal void Render(string value, float fraction)
        {
            _format = null;
            if (_value.text != value) _value.text = value;
            SetTarget(fraction);
        }

        internal void Meter(float value, float maximum)
        {
            bool maximumChanged = _maximum != maximum;
            _format = "{0:0} / {1:0}";
            _maximum = maximum;
            SetTarget(maximum > 0 ? value / maximum : 0);
            if (maximumChanged) Paint();
        }

        private void SetTarget(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            if (!_initialized)
            {
                _initialized = true;
                _from = _target = _shown = fraction;
                Paint();
                return;
            }
            if (Mathf.Approximately(fraction, _target)) return;
            _from = _shown;
            if (_trail != null && fraction < _shown)
            {
                _trailFrom = Mathf.Max(_shown, _trail.gameObject.activeSelf ? _trail.sizeDelta.x / _width : 0);
                _trailElapsed = 0;
                Width(_trail, _trailFrom);
            }
            else if (_trail != null && fraction >= _trailFrom)
            {
                _trail.gameObject.SetActive(false);
            }
            _target = fraction;
            _elapsed = 0;
        }

        internal void Tick(float dt)
        {
            if (!_initialized) return;
            if (_elapsed < .12f)
            {
                _elapsed += dt;
                float t = 1 - Mathf.Clamp01(_elapsed / .12f);
                _shown = Mathf.Lerp(_from, _target, 1 - t * t * t);
                Paint();
            }
            if (_trail == null || !_trail.gameObject.activeSelf) return;
            _trailElapsed += dt;
            float remaining = 1 - Mathf.Clamp01((_trailElapsed - .22f) / .38f);
            float fraction = Mathf.Max(_shown, Mathf.Lerp(_target, _trailFrom, remaining * remaining * remaining * remaining));
            Width(_trail, fraction);
            if (remaining == 0) _trail.gameObject.SetActive(false);
        }

        private void Paint()
        {
            Width(_fill, _shown);
            if (_format != null) _value.SetText(_format, _shown * _maximum, _maximum);
        }

        private void Width(RectTransform rect, float fraction)
        {
            float width = fraction * _width;
            rect.gameObject.SetActive(width > 0);
            if (!Mathf.Approximately(rect.sizeDelta.x, width))
                rect.sizeDelta = new Vector2(width, _height);
        }
    }
}
