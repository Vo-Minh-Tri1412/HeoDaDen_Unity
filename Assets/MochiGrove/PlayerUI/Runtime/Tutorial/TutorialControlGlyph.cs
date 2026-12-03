using System;
using UnityEngine;

namespace MochiGrove.PlayerUI.Tutorial
{
    [Serializable]
    public struct TutorialControlGlyph
    {
        [SerializeField] private string effectivePath;
        [SerializeField] private string deviceStyle;
        [SerializeField] private Sprite sprite;

        public TutorialControlGlyph(string effectivePath, Sprite sprite, string deviceStyle = null)
        {
            this.effectivePath = effectivePath;
            this.deviceStyle = deviceStyle;
            this.sprite = sprite;
        }

        public bool IsGeneric => string.IsNullOrEmpty(deviceStyle);
        public Sprite Sprite => sprite;

        public bool Matches(string path, string style) => !string.IsNullOrEmpty(path) &&
            string.Equals(path, effectivePath, StringComparison.OrdinalIgnoreCase) &&
            (IsGeneric || string.Equals(deviceStyle, style, StringComparison.OrdinalIgnoreCase));
    }
}
