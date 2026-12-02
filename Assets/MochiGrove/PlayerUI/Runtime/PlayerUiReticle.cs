using MochiGrove.PlayerFoundation.Contracts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiReticle
    {
        private readonly PlayerUiLayout _ui;
        private readonly RectTransform _root;
        private readonly CanvasGroup _dot, _diamond, _aim, _brush;
        private readonly Image _drawRing;
        private readonly Image[] _ticks = new Image[4];
        private readonly RectTransform _reject;
        private ActiveCastHudView _cast;
        private Color _accent;
        private bool _interact, _visible;
        private float _gap = 12, _blocked;

        internal PlayerUiReticle(PlayerUiLayout ui, RectTransform parent)
        {
            _ui = ui;
            _root = PlayerUiLayout.Dock(parent, "Crosshair", Vector2.one * .5f, Vector2.zero, 68, 68);
            var dot = PlayerUiGlyph.Create(_root, "DefaultDot", 31, 31, 6, 6, PlayerUiGlyph.Shape.Disc, ui.TextColor);
            _dot = Group(dot.rectTransform);
            var diamond = PlayerUiGlyph.Create(_root, "InteractDiamond", 27, 27, 14, 14, PlayerUiGlyph.Shape.Diamond, ui.Pink);
            _diamond = Group(diamond.rectTransform);
            var aim = PlayerUiLayout.Rect(_root, "AimTicks", 0, 0, 68, 68);
            _aim = Group(aim);
            for (int i = 0; i < _ticks.Length; i++)
            {
                var tick = _ticks[i] = PlayerUiLayout.Image(aim, "Tick", 0, 0, 2, 6, ui.Cyan);
                tick.rectTransform.anchorMin = tick.rectTransform.anchorMax = tick.rectTransform.pivot = Vector2.one * .5f;
                tick.rectTransform.localEulerAngles = new Vector3(0, 0, i * 90);
            }
            var brush = PlayerUiLayout.Rect(_root, "Brush", 0, 0, 68, 68);
            _brush = Group(brush);
            PlayerUiGlyph.Create(brush, "BrushTip", 25, 25, 18, 18, PlayerUiGlyph.Shape.Diamond, ui.Cyan);
            _drawRing = PlayerUiLayout.Image(brush, "DrawCountdown", 10, 10, 48, 48, ui.Cyan);
            _drawRing.sprite = ui.RingSprite;
            _drawRing.type = Image.Type.Filled;
            _drawRing.fillMethod = Image.FillMethod.Radial360;
            _drawRing.fillOrigin = (int)Image.Origin360.Top;
            _reject = PlayerUiLayout.Rect(_root, "InvalidCast", 0, 0, 68, 68);
            ui.Label(_reject, "Cross", "×", 12, 8, 44, 52, 31, TextAnchor.MiddleCenter, ui.Pink, true);
            _reject.gameObject.SetActive(false);
        }

        internal void Render(ActiveCastHudView cast, bool interact, Color accent, bool visible)
        {
            _cast = cast;
            _interact = interact;
            _accent = accent;
            _visible = visible;
        }

        internal void Reject() => _blocked = .25f;

        internal void Tick(float dt)
        {
            bool drawing = _visible && _cast.IsDrawing;
            bool aiming = _visible && _cast.IsAiming && !drawing;
            bool interact = _visible && _interact && !drawing && !aiming;
            Fade(_dot, _visible && !drawing && !aiming && !interact ? .65f : 0, dt);
            Fade(_diamond, interact ? 1 : 0, dt);
            Fade(_aim, aiming ? (_cast.AimReady ? 1 : .47f) : 0, dt);
            Fade(_brush, drawing ? 1 : 0, dt);
            Vector2 offset = Vector2.zero;
            if (drawing && Mouse.current != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    (RectTransform)_root.parent, Mouse.current.position.ReadValue(), _ui.Camera, out var local))
                offset = local;
            _root.anchoredPosition = offset;
            _drawRing.fillAmount = Mathf.Clamp01(_cast.DrawRemainingFraction);
            _drawRing.color = _cast.DrawBlocked ? _ui.Pink : _accent;
            _gap = Mathf.MoveTowards(_gap, _cast.AimReady ? 8 : 12, dt * (4 / .09f));
            for (int i = 0; i < _ticks.Length; i++)
            {
                _ticks[i].rectTransform.anchoredPosition = i switch
                {
                    0 => new Vector2(0, _gap), 1 => new Vector2(-_gap, 0),
                    2 => new Vector2(0, -_gap), _ => new Vector2(_gap, 0)
                };
                _ticks[i].color = _accent;
            }
            _blocked = Mathf.Max(0, _blocked - dt);
            _reject.gameObject.SetActive(_visible && (_blocked > 0 || aiming && !_cast.AimReady));
        }

        private static CanvasGroup Group(RectTransform rect)
        {
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = false;
            return group;
        }

        private static void Fade(CanvasGroup group, float alpha, float dt) =>
            group.alpha = Mathf.MoveTowards(group.alpha, alpha, dt / .09f);
    }
}
