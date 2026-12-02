using MochiGrove.PlayerFoundation.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiToast
    {
        private readonly CanvasGroup _group;
        private readonly TextMeshProUGUI _text;
        private readonly Image _accent, _icon;
        private readonly PlayerUiLayout _ui;
        private float _age, _hold, _pulse;
        private float _position;
        internal RectTransform Root { get; }
        internal string Message { get; private set; }
        internal ToastPriority Priority { get; private set; }
        internal bool Expired => _age >= _hold + .22f;

        internal PlayerUiToast(PlayerUiLayout ui, RectTransform parent)
        {
            _ui = ui;
            Root = ui.Frame(parent, "Toast", 0, 0, 310, 54, true, 9).rectTransform;
            _group = Root.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _accent = PlayerUiLayout.Image(Root, "Priority", 8, 11, 3, 32, ui.Edge);
            _icon = PlayerUiLayout.Image(Root, "NoticeIcon", 17, 12, 30, 30, Color.white);
            _text = ui.Label(Root, "Notice", "", 19, 4, 277, 46, 16);
            Root.gameObject.SetActive(false);
        }

        internal void Show(string message, ToastPriority priority, Sprite icon, float slot, bool pulse)
        {
            if (!pulse)
            {
                _position = slot;
                _age = 0;
                Root.gameObject.SetActive(true);
                Tick(0, slot);
            }
            Message = _text.text = message;
            Priority = priority;
            _icon.sprite = icon;
            _icon.enabled = icon;
            PlayerUiLayout.Place(_text.rectTransform, icon ? 55 : 19, 4, icon ? 241 : 277, 46);
            _accent.color = priority == ToastPriority.Critical ? _ui.Pink :
                priority == ToastPriority.Progress ? _ui.Cyan : _ui.Edge;
            _pulse = pulse ? 1 : 0;
            _age = pulse ? .18f : 0;
            _hold = priority == ToastPriority.Critical ? 5 : priority == ToastPriority.Progress ? 4 : 3.5f;
        }

        internal void Tick(float dt, float slot)
        {
            _age += dt;
            _pulse = Mathf.MoveTowards(_pulse, 0, dt / .16f);
            _position = Mathf.MoveTowards(_position, slot, dt * (62 / .15f));
            float enter = 1 - Mathf.Clamp01(_age / .18f);
            float exit = Mathf.Clamp01((_age - _hold) / .22f);
            _group.alpha = 1 - Mathf.Max(enter * enter * enter, exit * exit * exit);
            Root.anchoredPosition = new Vector2(28 * (1 - _group.alpha), -_position);
            Root.localScale = Vector3.one * (1 + _pulse * .04f);
        }

        internal void Hide() => Root.gameObject.SetActive(false);
    }
}
