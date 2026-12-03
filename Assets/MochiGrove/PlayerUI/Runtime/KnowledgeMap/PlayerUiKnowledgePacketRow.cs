using System;
using TMPro;
using UnityEngine;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiKnowledgePacketRow
    {
        private readonly PlayerUiControl button;
        private readonly TextMeshProUGUI text, open;
        private readonly float width;
        private Action read;

        internal PlayerUiKnowledgePacketRow(PlayerUiLayout ui, Transform parent, float width)
        {
            this.width = width;
            button = ui.Button(parent, "OrbPacket", null, 0, 0, width, 56, () => read?.Invoke());
            text = ui.Label(button.transform, "Status", "", 10, 2, width - 20, 52, 15);
            open = ui.Label(button.transform, "ReadLetter",
                PlayerUiKnowledgePresentation.Copy("letter_read", "Read"), width - 64, 2, 54, 52, 14,
                TextAnchor.MiddleRight, ui.Cyan);
        }

        internal void Show(int index, string status, Action read)
        {
            this.read = read;
            button.gameObject.SetActive(true);
            button.interactable = read != null;
            open.enabled = read != null;
            text.text = status;
            PlayerUiLayout.Place(text.rectTransform, 10, 2, width - (read != null ? 80 : 20), 52);
            PlayerUiLayout.Place((RectTransform)button.transform, 0, index * 62, width, 56);
        }

        internal void Hide()
        {
            read = null;
            button.gameObject.SetActive(false);
        }
    }
}
