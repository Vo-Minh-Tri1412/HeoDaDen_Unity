using MochiGrove.Gameplay.Runtime.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiNeedMeter
    {
        private readonly PlayerUiBar _bar;
        private readonly CanvasGroup _details;
        private readonly Image _ring, _icon;
        private readonly Color _accent, _warning;
        private readonly string _name;
        private readonly Sprite _sprite;
        private float _fullness = 1;
        private bool _critical;

        internal PlayerUiNeedMeter(PlayerUiLayout ui, Transform parent, string name, string iconKey,
            float x, float y, Color accent)
        {
            _name = name;
            _accent = accent;
            _warning = ui.Pink;
            var root = PlayerUiLayout.Rect(parent, name + "Need", x, y, 211, 36);
            _sprite = ui.Icon(iconKey);
            _icon = PlayerUiLayout.Image(root, "NeedIcon", 6, 6, 24, 24, accent);
            _icon.sprite = _sprite;
            _ring = PlayerUiLayout.Image(root, "Fullness", 1, 1, 34, 34, accent);
            _ring.sprite = ui.RingSprite;
            _ring.type = Image.Type.Filled;
            _ring.fillMethod = Image.FillMethod.Radial360;
            _ring.fillOrigin = (int)Image.Origin360.Top;
            var frame = PlayerUiLayout.Rect(root, "Details", 39, 0, 172, 36);
            _details = frame.gameObject.AddComponent<CanvasGroup>();
            _details.alpha = 0;
            _bar = new PlayerUiBar(ui, frame, name, iconKey, "◇", 0, 0, 172, 36, accent);
        }

        internal void Render(float value, PlayerUiToasts toasts)
        {
            _fullness = Mathf.Clamp01(value / 100);
            _bar.Render($"{_fullness:P0}", _fullness);
            bool critical = _fullness < .15f;
            if (critical && !_critical)
                toasts.Push(GameStrings.Format("hud.need_critical", _name), icon: _sprite);
            _critical = critical;
        }

        internal void Tick(float dt, float time)
        {
            _bar.Tick(dt);
            _details.alpha = Mathf.MoveTowards(_details.alpha, _fullness < .35f ? 1 : 0, dt / .2f);
            float alpha = _critical ? .58f + .42f * Mathf.Sin(time * Mathf.PI * 2 / 1.2f) : _fullness > .6f ? .55f : 1;
            _ring.color = PlayerUiFrame.WithAlpha(_critical ? _warning : _accent, alpha);
            _ring.fillAmount = _fullness;
            _icon.color = PlayerUiFrame.WithAlpha(_critical ? _warning : _accent, _critical ? alpha : 1);
        }
    }
}
