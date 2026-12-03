using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.PlayerFoundation.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiNeedMeter
    {
        private readonly PlayerUiBar _bar;
        private readonly Image _ring, _icon;
        private readonly Color _accent;
        private static readonly Color Warning = new Color32(240, 164, 60, 255);
        private static readonly Color Danger = new Color32(232, 74, 82, 255);
        private readonly string _name;
        private readonly Sprite _sprite;
        private float _fullness = 1;
        private bool _critical;

        internal PlayerUiNeedMeter(PlayerUiLayout ui, Transform parent, string name, string iconKey,
            float x, float y, Color accent)
        {
            _name = name;
            _accent = accent;
            var root = PlayerUiLayout.Rect(parent, name + "Need", x, y, 211, 49);
            _sprite = ui.Icon(iconKey);
            _icon = PlayerUiLayout.Image(root, "NeedIcon", 8, 8, 33, 33, accent);
            _icon.sprite = _sprite;
            _ring = PlayerUiLayout.Image(root, "Fullness", 1, 1, 47, 47, accent);
            _ring.sprite = ui.RingSprite;
            _ring.type = Image.Type.Filled;
            _ring.fillMethod = Image.FillMethod.Radial360;
            _ring.fillOrigin = (int)Image.Origin360.Top;
            _bar = new PlayerUiBar(ui, root, name, null, null, 52, 4, 159, 41, accent);
        }

        internal void Render(float value, PlayerUiToasts toasts)
        {
            _fullness = Mathf.Clamp01(value / 100);
            _bar.Render($"{_fullness:P0}", _fullness);
            bool critical = _fullness < .15f;
            if (critical && !_critical)
                toasts.Push(GameStrings.Format("hud.need_critical", _name), ToastPriority.Critical, _sprite);
            _critical = critical;
        }

        internal void Tick(float dt, float time)
        {
            _bar.Tick(dt);
            float pulse = _critical ? .77f + .23f * Mathf.Sin(time * Mathf.PI * 2 / 1.2f) : 1;
            Color tint = _critical ? Danger : _fullness < .35f ? Warning : _accent;
            _ring.color = PlayerUiFrame.WithAlpha(tint, pulse);
            _ring.fillAmount = _fullness;
            _icon.color = PlayerUiFrame.WithAlpha(tint, pulse);
        }
    }
}
