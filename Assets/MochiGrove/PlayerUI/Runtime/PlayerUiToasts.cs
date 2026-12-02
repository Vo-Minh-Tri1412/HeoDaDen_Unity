using System.Collections.Generic;
using MochiGrove.PlayerFoundation.Contracts;
using UnityEngine;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiToasts
    {
        private readonly PlayerUiLayout _ui;
        private readonly PlayerUiToast[] _slots;
        private readonly List<PlayerUiToast> _visible = new(3);
        private readonly Dictionary<string, float> _lastArrival = new();
        private long? _sequence;
        private readonly RectTransform _stack;
        internal string LatestMessage => _visible.Count > 0 ? _visible[_visible.Count - 1].Message : null;

        internal void SetVisible(bool visible) => _stack.gameObject.SetActive(visible);

        internal PlayerUiToasts(PlayerUiLayout ui, RectTransform parent)
        {
            _ui = ui;
            var stack = _stack = PlayerUiLayout.Rect(parent, "ToastQueue", 0, 0, 310, 178);
            stack.anchorMin = stack.anchorMax = new Vector2(1, .5f);
            stack.anchoredPosition = new Vector2(-330, -36);
            _slots = new[] { new PlayerUiToast(ui, stack), new PlayerUiToast(ui, stack), new PlayerUiToast(ui, stack) };
        }

        internal void Render(PlayerToastView? latest)
        {
            if (!latest.HasValue || _sequence == latest.Value.SequenceId) return;
            var toast = latest.Value;
            _sequence = toast.SequenceId;
            Push(toast.Message, toast.Priority, toast.Icon);
        }

        internal void Push(string text, ToastPriority priority = ToastPriority.Standard, Sprite icon = null)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            float now = Time.unscaledTime;
            if (_lastArrival.TryGetValue(text, out float last) && now - last < 2)
            {
                for (int i = 0; i < _visible.Count; i++)
                {
                    if (_visible[i].Message != text) continue;
                    _visible[i].Show(text, priority, icon, i * 62, pulse: true);
                    _lastArrival[text] = now;
                    return;
                }
            }
            PlayerUiToast card = null;
            if (_visible.Count == _slots.Length)
            {
                int candidate = 0;
                for (int i = 1; i < _visible.Count; i++)
                    if (_visible[i].Priority < _visible[candidate].Priority) candidate = i;
                if (priority < _visible[candidate].Priority) return;
                card = _visible[candidate];
                _lastArrival.Remove(card.Message);
                _visible.RemoveAt(candidate);
            }
            else
            {
                foreach (var slot in _slots)
                    if (!_visible.Contains(slot)) { card = slot; break; }
            }

            card.Show(text, priority, icon, _visible.Count * 62, pulse: false);
            _visible.Add(card);
            _lastArrival[text] = now;
            if (priority == ToastPriority.Critical) _ui.PlayCue?.Invoke("ui.toast_alert");
            if (priority == ToastPriority.Progress) _ui.PlayCue?.Invoke("ui.toast_progress");
        }

        internal void Tick(float dt)
        {
            for (int i = 0; i < _visible.Count;)
            {
                var card = _visible[i];
                card.Tick(dt, i * 62);
                if (!card.Expired) { i++; continue; }
                _lastArrival.Remove(card.Message);
                card.Hide();
                _visible.RemoveAt(i);
            }
        }

        internal void Reset()
        {
            foreach (var toast in _slots) toast.Hide();
            _visible.Clear();
            _lastArrival.Clear();
            _sequence = null;
        }
    }
}
