using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static MochiGrove.PlayerUI.PlayerUiKnowledgePresentation;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiKnowledgeTimeline
    {
        private readonly Slider slider;
        private readonly TextMeshProUGUI label;
        private readonly PlayerUiControl live;
        private int liveMinute = -1;
        internal double? PreviewMinute { get; private set; }

        internal PlayerUiKnowledgeTimeline(PlayerUiLayout ui, RectTransform root, Action changed)
        {
            var frame = ui.Frame(root, "KnowledgeTimeline", 393, 884, 903, 54, true);
            frame.Style(PlayerUiFrame.WithAlpha(ui.Panel, 1), ui.Edge, ui.Pink * .6f, 10);
            label = ui.Label(frame.transform, "Time", "", 14, 4, 267, 45, 15);
            var track = PlayerUiLayout.Rect(frame.transform, "DaySlider", 282, 10, 474, 34);
            PlayerUiLayout.Image(track, "Track", 0, 15, 474, 4, ui.Edge);
            var handle = PlayerUiGlyph.Create(track, "TimeHandle", 0, 0, 18, 34, PlayerUiGlyph.Shape.Diamond, ui.Cyan);
            handle.raycastTarget = true;
            var hit = track.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            slider = track.gameObject.AddComponent<Slider>();
            slider.minValue = 0;
            slider.maxValue = 1439;
            slider.wholeNumbers = true;
            handle.rectTransform.anchorMin = handle.rectTransform.anchorMax = new Vector2(0, .5f);
            handle.rectTransform.pivot = new Vector2(.5f, .5f);
            handle.rectTransform.anchoredPosition = Vector2.zero;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.onValueChanged.AddListener(value =>
            {
                PreviewMinute = value;
                Paint();
                changed();
            });
            live = ui.Button(frame.transform, "Live", Copy("live_button", "Live"), 778, 8, 108, 38, () =>
            {
                PreviewMinute = null;
                if (liveMinute >= 0) slider.SetValueWithoutNotify(liveMinute);
                Paint();
                changed();
            });
            Paint();
        }

        internal void Render(int minute)
        {
            if (liveMinute == minute) return;
            liveMinute = minute;
            if (PreviewMinute.HasValue) return;
            slider.SetValueWithoutNotify(minute);
            Paint();
        }

        private void Paint()
        {
            slider.interactable = liveMinute >= 0;
            live.Present(!PreviewMinute.HasValue, Color.cyan, null);
            label.text = PreviewMinute.HasValue ? Copy("preview_time", "Learned routes at {0}", Clock((int)PreviewMinute.Value)) :
                liveMinute >= 0 ? Copy("live_time", "Live · {0}", Clock(liveMinute)) : Copy("live_button", "Live");
        }
    }
}
