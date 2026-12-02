using UnityEngine;

namespace MochiGrove.PlayerFoundation.Contracts
{
    public readonly struct InteractPromptView
    {
        public string KeyHint { get; }
        public string Label { get; }
        public string SubHint { get; }
        public Vector3 WorldPosition { get; }
        public bool ScreenAnchored { get; }

        public InteractPromptView(string keyHint, string label, string subHint, Vector3 worldPosition, bool screenAnchored)
        {
            KeyHint = keyHint;
            Label = label;
            SubHint = subHint;
            WorldPosition = worldPosition;
            ScreenAnchored = screenAnchored;
        }
    }
}
