using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    public sealed partial class PlayerUiView
    {
        private RectTransform _dialogueCard;
        private RectTransform _dialogueOptions;
        private TextMeshProUGUI _dialogueText;
        private readonly List<(PlayerUiControl Button, TextMeshProUGUI Label)> _dialogueButtons = new();
        private Action<int> _pickDialogue;
        private Action _leaveDialogue;

        public void ShowDialogue(string line, IReadOnlyList<string> options, Action<int> choose, Action leave)
        {
            Build();
            if (!_dialogueCard)
            {
                _dialogueCard = PlayerUiLayout.Rect(_knowledgeOverlay, "Dialogue", 548, 667, 576, 236);
                var frame = _layout.Frame(_dialogueCard, "Card", 0, 0, 576, 236, true);
                frame.raycastTarget = true;
                _dialogueText = _layout.Label(frame.transform, "Line", "", 20, 15, 536, 65, 20);
                _dialogueOptions = PlayerUiLayout.Rect(frame.transform, "Choices", 20, 84, 536, 92);
                _layout.Button(frame.transform, "Leave", GameStrings.Get("dialogue.leave"), 20, 185, 536, 36,
                    () => _leaveDialogue?.Invoke());
            }
            _pickDialogue = choose;
            _leaveDialogue = leave;
            _dialogueText.text = line;
            _dialogueCard.SetAsLastSibling();
            _dialogueCard.gameObject.SetActive(true);
            for (int i = 0; i < options.Count; i++)
            {
                if (i == _dialogueButtons.Count)
                {
                    int index = i;
                    var control = _layout.Button(_dialogueOptions, "Option" + i, null, 0, i * 44, 536, 40,
                        () => _pickDialogue?.Invoke(index));
                    var label = _layout.Label(control.transform, "Label", "", 5, 0, 526, 40, 16,
                        TextAnchor.MiddleCenter);
                    _dialogueButtons.Add((control, label));
                }
                var (button, text) = _dialogueButtons[i];
                button.gameObject.SetActive(true);
                text.text = options[i];
            }
            for (int i = options.Count; i < _dialogueButtons.Count; i++) _dialogueButtons[i].Button.gameObject.SetActive(false);
            if (options.Count > 0) EventSystem.current?.SetSelectedGameObject(_dialogueButtons[0].Button.gameObject);
        }

        public void HideDialogue()
        {
            _pickDialogue = null;
            _leaveDialogue = null;
            if (!_dialogueCard) return;
            var selected = EventSystem.current?.currentSelectedGameObject;
            if (selected && selected.transform.IsChildOf(_dialogueCard)) EventSystem.current.SetSelectedGameObject(null);
            _dialogueCard.gameObject.SetActive(false);
        }
    }
}
