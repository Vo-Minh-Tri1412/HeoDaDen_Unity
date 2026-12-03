using MochiGrove.Gameplay.Runtime.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static MochiGrove.PlayerUI.PlayerUiKnowledgePresentation;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiOrbLetterPanel
    {
        private readonly RectTransform overlay;
        private readonly TextMeshProUGUI title, text;
        private readonly PlayerUiKnowledgeScroll body;
        private readonly RawImage image;
        private readonly TextMeshProUGUI imageEmpty;
        private readonly PlayerUiControl closeButton;
        private GameObject previousFocus;

        internal bool IsOpen => overlay.gameObject.activeSelf;

        internal PlayerUiOrbLetterPanel(PlayerUiLayout ui, RectTransform parent)
        {
            overlay = PlayerUiLayout.Rect(parent, "OrbLetter", 0, 53, PlayerUiLayout.Width, PlayerUiLayout.Height - 53);
            overlay.gameObject.AddComponent<Image>().color = new Color32(13, 8, 20, 191);
            var panel = ui.Frame(overlay, "Letter", 348, 155, 976, 530, true).transform;
            ui.Heading(panel, Copy("letter", "Orb letter"), 20, 16, 610);
            closeButton = ui.Button(panel, "Close", Copy("close", "Close"), 832, 15, 119, 37, () => Close());
            title = ui.Label(panel, "Subject", "", 24, 66, 928, 46, 24, bold: true);
            PlayerUiLayout.Line(panel, 24, 117, 928, ui.Edge);
            body = new PlayerUiKnowledgeScroll(panel, "LetterBody", 22, 134, 566, 367);
            text = ui.Label(body.Content, "Text", "", 10, 0, 546, 360, 18, TextAnchor.UpperLeft);
            var attachment = ui.Frame(panel, "Attachment", 609, 134, 343, 367).transform;
            imageEmpty = ui.Label(attachment, "ImageSlot", Copy("letter_empty_image", "No image attached"), 8, 8,
                327, 351, 15, TextAnchor.MiddleCenter, ui.Muted);
            image = PlayerUiLayout.Raw(attachment, "Image", 8, 8, 327, 351);
            overlay.gameObject.SetActive(false);
        }

        internal void Show(PlayerUiOrbLetter letter)
        {
            var events = EventSystem.current;
            previousFocus = events?.currentSelectedGameObject;
            overlay.SetAsLastSibling();
            overlay.gameObject.SetActive(true);
            events?.SetSelectedGameObject(closeButton.gameObject);
            title.text = GameStrings.Get(letter.TitleKey);
            body.SetText(text, GameStrings.Get(letter.BodyKey));
            body.Rewind();
            image.texture = letter.Image;
            image.enabled = letter.Image != null;
            imageEmpty.enabled = !image.enabled;
            if (image.enabled)
            {
                float scale = Mathf.Min(327f / letter.Image.width, 351f / letter.Image.height);
                float w = letter.Image.width * scale, h = letter.Image.height * scale;
                PlayerUiLayout.Place(image.rectTransform, (343 - w) / 2, (367 - h) / 2, w, h);
            }
        }

        internal bool Close()
        {
            if (!IsOpen) return false;
            var events = EventSystem.current;
            if (events?.currentSelectedGameObject?.transform.IsChildOf(overlay) == true)
                events.SetSelectedGameObject(previousFocus != null && previousFocus.activeInHierarchy ? previousFocus : null);
            previousFocus = null;
            overlay.gameObject.SetActive(false);
            image.texture = null;
            title.text = text.text = "";
            return true;
        }
    }
}
