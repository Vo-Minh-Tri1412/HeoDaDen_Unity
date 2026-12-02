using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    [AddComponentMenu("")]
    public sealed class PlayerUiControl : Button, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerMoveHandler
    {
        private PlayerUiFrame _frame;
        private PlayerUiLayout _layout;
        private bool _picked;
        private bool _tab;
        private bool _dragging;
        private bool _litRim;
        private Color _accent;
        private string _tip;
        private Sprite _tooltipIcon;
        private SelectionState _state;
        private float _hoverProgress, _focusProgress, _pickProgress, _pressProgress;
        private bool _pointerOver, _focused, _tipRequested;
        private float _tipAt;
        private Vector2 _tipPosition;
        internal bool LiftWhenPicked;
        internal RectTransform MotionTarget;
        private Vector2 _slotPosition;
        internal Action BeginDrag;
        internal Action EndDrag;
        internal Action Drop;

        internal void Configure(PlayerUiFrame frame, PlayerUiLayout layout, bool tab)
        {
            _frame = frame;
            _layout = layout;
            _tab = tab;
            _accent = layout.Pink;
            transition = Transition.None;
            targetGraphic = frame;
            _slotPosition = frame.rectTransform.anchoredPosition;
            Paint();
        }

        internal void Present(bool picked, Color accent, string tooltip, Sprite icon = null)
        {
            _tip = tooltip;
            _tooltipIcon = icon;
            Color next = accent.a > 0 ? accent : _layout.Pink;
            if (_picked == picked && _accent == next) return;
            _picked = picked;
            _accent = next;
            Paint();
        }

        internal void UseTransparentFrame(RectTransform motionTarget)
        {
            _frame.Style(Color.clear, Color.clear, Color.clear, 0);
            _frame = null;
            MotionTarget = motionTarget;
        }

        internal void SetLitRim(bool value)
        {
            if (_litRim == value) return;
            _litRim = value;
            Paint();
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            _state = state;
            Paint();
            base.DoStateTransition(state, instant);
        }

        private void Update()
        {
            if (_layout == null) return;
            bool interactive = IsInteractable();
            float delta = Time.unscaledDeltaTime;
            bool changed = Advance(ref _hoverProgress, interactive && _pointerOver && !_dragging, delta, .1f);
            changed |= Advance(ref _focusProgress, interactive && _focused, delta, .14f);
            changed |= Advance(ref _pickProgress, interactive && _picked, delta, .14f);
            changed |= Advance(ref _pressProgress, interactive && _state == SelectionState.Pressed, delta, .06f);
            if (changed) Paint();
            var target = MotionTarget != null ? MotionTarget : targetGraphic.rectTransform;
            if (LiftWhenPicked) target.anchoredPosition = _slotPosition + Vector2.up * (4 * _pickProgress);
            target.localScale = Vector3.one * (1 + .02f * Mathf.Max(_hoverProgress, _focusProgress) -
                .03f * _pressProgress + (LiftWhenPicked ? .06f * _pickProgress : 0));
            if (_tipRequested && Time.unscaledTime >= _tipAt)
            {
                _tipRequested = false;
                if (interactive && !_dragging) _layout.ShowTooltip(this, _tip, _tooltipIcon, _tipPosition);
            }
        }

        private static bool Advance(ref float value, bool active, float delta, float duration)
        {
            float next = Mathf.MoveTowards(value, active ? 1 : 0, delta / duration);
            if (next == value) return false;
            value = next;
            return true;
        }

        protected override void OnDisable()
        {
            _pointerOver = _focused = _dragging = _tipRequested = false;
            _hoverProgress = _focusProgress = _pressProgress = 0;
            _layout?.HideTooltip(this);
            base.OnDisable();
        }

        private void Paint()
        {
            if (_frame == null) return;
            bool disabled = _state == SelectionState.Disabled;
            float hover = disabled ? 0 : Mathf.SmoothStep(0, 1, _hoverProgress);
            float focus = disabled ? 0 : Mathf.SmoothStep(0, 1, _focusProgress);
            float selected = disabled ? 0 : Mathf.SmoothStep(0, 1, _pickProgress);
            float pressed = disabled ? 0 : Mathf.SmoothStep(0, 1, _pressProgress);
            var neutral = _tab ? PlayerUiFrame.WithAlpha(_layout.Cell, .57f) : _layout.Cell;
            var fill = Color.Lerp(neutral, new Color32(82, 45, 105, 247), hover * .87f);
            fill = Color.Lerp(fill, PlayerUiFrame.WithAlpha(_accent * (.31f + .11f * hover), .98f), selected);
            fill = Color.Lerp(fill, new Color32(49, 28, 68, 255), pressed * .8f);
            var edge = disabled ? _layout.Faint : Color.Lerp(_tab ? _layout.Faint : _layout.Edge,
                new Color32(223, 185, 245, 255), hover);
            if (_litRim && !disabled) edge = Color.Lerp(edge, Color.Lerp(_accent, Color.white, .72f), .60f);
            edge = Color.Lerp(edge, Color.Lerp(_accent, Color.white, .55f), selected);
            var glowTint = Color.Lerp(new Color32(199, 113, 238, 255), _accent, selected);
            float glowAlpha = disabled ? 0 : Mathf.Clamp01(Mathf.Max(_litRim ? .42f : 0, Mathf.Max(hover * .71f, selected * .98f)));
            var glow = PlayerUiFrame.WithAlpha(glowTint, glowAlpha);
            _frame.Style(fill, edge, glow, _tab ? 22 : 8, _tab, Mathf.Max(hover * .72f, selected), focus);
        }

        public override void OnPointerEnter(PointerEventData data)
        {
            base.OnPointerEnter(data);
            _pointerOver = true;
            if (IsInteractable()) _layout?.HoverCue();
            if (!_dragging) QueueTooltip(data.position);
        }

        public override void OnPointerExit(PointerEventData data)
        {
            base.OnPointerExit(data);
            _pointerOver = _tipRequested = false;
            _layout?.HideTooltip(this);
        }

        public void OnPointerMove(PointerEventData data)
        {
            if (_tipRequested && _pointerOver) _tipPosition = data.position;
        }

        public override void OnPointerDown(PointerEventData data)
        {
            _tipRequested = false;
            _layout?.HideTooltip(this);
            base.OnPointerDown(data);
        }

        public override void OnSelect(BaseEventData data)
        {
            base.OnSelect(data);
            _focused = data is not PointerEventData;
            if (!_focused || _layout == null) return;
            if (IsInteractable()) _layout.HoverCue();
            var rect = (RectTransform)transform;
            QueueTooltip(RectTransformUtility.WorldToScreenPoint(_layout.Camera, rect.TransformPoint(rect.rect.max)));
        }

        public override void OnDeselect(BaseEventData data)
        {
            base.OnDeselect(data);
            _focused = _tipRequested = false;
            _layout?.HideTooltip(this);
        }

        private void QueueTooltip(Vector2 position)
        {
            if (string.IsNullOrWhiteSpace(_tip) || !IsInteractable()) return;
            _tipPosition = position;
            _tipAt = Time.unscaledTime + .28f;
            _tipRequested = true;
        }

        public void OnBeginDrag(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || BeginDrag == null) return;
            _dragging = true;
            _tipRequested = false;
            _layout.HideTooltip(this);
            _layout.PlayCue?.Invoke("ui.item_lift");
            BeginDrag.Invoke();
        }

        public void OnDrag(PointerEventData data) { }

        public void OnEndDrag(PointerEventData data)
        {
            if (!_dragging) return;
            _dragging = false;
            EndDrag?.Invoke();
        }

        public void OnDrop(PointerEventData data) => Drop?.Invoke();
    }
}
