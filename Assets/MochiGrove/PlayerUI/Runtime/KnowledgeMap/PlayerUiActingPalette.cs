using System;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.PlayerMap.Runtime.Knowledge;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static MochiGrove.PlayerUI.PlayerUiKnowledgePresentation;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiActingPalette : IDisposable
    {
        private readonly PlayerActing acting;
        private readonly Func<long> tick;
        private readonly Func<bool> canAct;
        private readonly RectTransform overlay;
        private readonly PlayerUiControl first;

        internal PlayerUiActingPalette(PlayerUiLayout ui, RectTransform root, PlayerActing acting,
            Func<long> tick, Func<bool> canAct)
        {
            this.acting = acting ?? throw new ArgumentNullException(nameof(acting));
            this.tick = tick ?? throw new ArgumentNullException(nameof(tick));
            this.canAct = canAct ?? throw new ArgumentNullException(nameof(canAct));
            overlay = PlayerUiLayout.Rect(root, "ActingPalette", 0, 0, PlayerUiLayout.Width, PlayerUiLayout.Height);
            overlay.gameObject.AddComponent<Image>().color = new Color32(13, 8, 20, 112);
            var panel = ui.Frame(overlay, "Acting", 558, 284, 556, 373, true).transform;
            ui.Heading(panel, Copy("acting", "Acting reactions"), 10, 13, 340);
            var close = ui.Button(panel, "Close", Copy("close", "Close"), 420, 11, 118, 38, () => Close());
            var scroll = new PlayerUiKnowledgeScroll(panel, "Reactions", 18, 63, 520, 286);
            int index = 0;
            foreach (var reaction in acting.Reactions.OrderBy(value => value.Id, StringComparer.Ordinal))
            {
                var button = ui.Button(scroll.Content, reaction.Id, GameStrings.Get(reaction.NameKey), 0, index++ * 52,
                    520, 45, () =>
                    {
                        if (acting.TryAct(reaction.Id, this.tick(), this.canAct())) Close();
                    });
                first ??= button;
            }
            scroll.SetHeight(index * 52);
            if (index == 0)
                ui.Label(scroll.Content, "Empty", Copy("acting_empty", "No reactions available"), 10, 0, 500, 46, 16);
            first ??= close;
            overlay.gameObject.SetActive(false);
        }

        internal void Toggle(string controlPath)
        {
            if (Close()) return;
            if (!acting.TryOpenPalette(PlayerActing.OpenActionName, controlPath, canAct())) return;
            overlay.SetAsLastSibling();
            overlay.gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(first.gameObject);
        }

        internal void Render()
        {
            if (overlay.gameObject.activeSelf && (!acting.PaletteOpen || !canAct()))
                Close();
        }

        internal bool Close()
        {
            if (!overlay.gameObject.activeSelf) return false;
            acting.ClosePalette();
            var eventSystem = EventSystem.current;
            if (eventSystem?.currentSelectedGameObject?.transform.IsChildOf(overlay) == true)
                eventSystem.SetSelectedGameObject(null);
            overlay.gameObject.SetActive(false);
            return true;
        }

        public void Dispose()
        {
            Close();
            UnityEngine.Object.Destroy(overlay.gameObject);
        }
    }
}
