using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.PlayerMap.Runtime;
using MochiGrove.PlayerMap.Runtime.Knowledge;
using TMPro;
using UnityEngine;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiCornerNotices
    {
        private readonly RectTransform root;
        private readonly List<CornerNotice> active = new();
        private readonly TextMeshProUGUI[] labels = new TextMeshProUGUI[3];

        internal PlayerUiCornerNotices(PlayerUiLayout ui, RectTransform overlay)
        {
            root = PlayerUiLayout.Dock(overlay, "IncidentNotices", Vector2.up, new Vector2(44, -284), 366, 190);
            for (int i = 0; i < labels.Length; i++)
            {
                var frame = ui.Frame(root, "Incident", 0, i * 64, 366, 58, true);
                PlayerUiLayout.Image(frame.transform, "Accent", 9, 10, 2, 38, ui.Pink);
                labels[i] = ui.Label(frame.transform, "Text", "", 22, 4, 326, 50, 16);
            }
            Clear();
        }

        // Host supplies W3a's committed stream for the current attempt.
        internal void Render(CornerNotifications notices, long tick)
        {
            notices.Collect(tick, active);
            for (int i = 0; i < labels.Length; i++)
            {
                int index = active.Count - 1 - i;
                labels[i].transform.parent.gameObject.SetActive(index >= 0);
                if (index >= 0) labels[i].text = GameStrings.Get(active[index].TextKey);
            }
            root.gameObject.SetActive(active.Count > 0);
        }

        internal void Clear()
        {
            active.Clear();
            foreach (var label in labels) label.text = "";
            root.gameObject.SetActive(false);
        }
    }
}
