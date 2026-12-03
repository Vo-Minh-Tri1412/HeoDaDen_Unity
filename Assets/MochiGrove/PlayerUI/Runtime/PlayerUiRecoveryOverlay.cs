using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.PlayerFoundation.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiRecoveryOverlay
    {
        private readonly RectTransform _root;
        private readonly CanvasGroup _group;
        private readonly TextMeshProUGUI _title, _cause, _clock, _elapsed;
        private readonly PlayerUiBar _bar;
        private bool _recovering;
        private float _age, _progress;
        private double _startWorld;

        internal PlayerUiRecoveryOverlay(PlayerUiLayout ui, RectTransform parent)
        {
            _root = PlayerUiLayout.Rect(parent, "RecoveryOverlay", 0, 0, 0, 0);
            PlayerUiLayout.Stretch(_root);
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            var dim = PlayerUiLayout.Image(_root, "Dimming", 0, 0, 0, 0, new Color32(18, 11, 25, 210));
            PlayerUiLayout.Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            var center = PlayerUiLayout.Dock(_root, "RecoveryCenter", Vector2.one * .5f, Vector2.zero, 540, 235);
            var card = ui.Frame(center, "RecoveryCard", 0, 0, 540, 235, true, 14);
            _title = ui.Label(card.transform, "Title", "", 20, 14, 500, 39, 26, TextAnchor.MiddleCenter, bold: true);
            _cause = ui.Label(card.transform, "Cause", "", 20, 52, 500, 26, 20, TextAnchor.MiddleCenter);
            _clock = ui.Label(card.transform, "Clock", "", 20, 86, 500, 28, 22, TextAnchor.MiddleCenter, ui.Muted);
            _bar = new PlayerUiBar(ui, card.transform, GameStrings.Get("hud.recovery_progress"), "need_rest", "☾",
                50, 121, 440, 40, ui.Pink, standalone: false);
            _elapsed = ui.Label(card.transform, "Elapsed", "", 20, 165, 500, 24, 15, TextAnchor.MiddleCenter, ui.Muted);
            ui.Label(card.transform, "Consequences", GameStrings.Get("hud.recovery_consequences"),
                20, 194, 500, 22, 15, TextAnchor.MiddleCenter, ui.Muted);
            Hide();
        }

        internal void Render(PlayerViewState data)
        {
            if (data.Recovering && !_recovering)
            {
                _cause.text = data.DeathCause ?? string.Empty;
                _startWorld = data.WorldSeconds;
                _age = 0;
                _root.gameObject.SetActive(true);
                _root.SetAsLastSibling();
            }
            _recovering = data.Recovering;
            if (!_recovering) return;
            _progress = Mathf.Clamp01(data.RecoveryProgress);
            _clock.text = PlayerUiHud.Clock(data.WorldHour);
            int seconds = Mathf.Max(0, (int)(data.WorldSeconds - _startWorld));
            _elapsed.text = GameStrings.Format("hud.recovery_elapsed", seconds / 60, seconds % 60);
            _bar.Render($"{_progress:P0}", _progress);
        }

        internal void Tick(float dt)
        {
            if (!_root.gameObject.activeSelf) return;
            _age += dt;
            _title.text = GameStrings.Get(_age < 1.2f ? "hud.collapse" : "hud.time_passes");
            _bar.Tick(dt);
            _group.blocksRaycasts = _recovering;
            _group.alpha = Mathf.MoveTowards(_group.alpha, _recovering ? 1 : 0, dt / (_recovering ? .4f : .5f));
            if (!_recovering && _group.alpha == 0) Hide();
        }

        internal void Hide()
        {
            _recovering = false;
            _group.alpha = 0;
            _group.blocksRaycasts = false;
            _root.gameObject.SetActive(false);
        }
    }
}
