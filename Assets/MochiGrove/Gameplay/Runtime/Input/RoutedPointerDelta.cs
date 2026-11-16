using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Input
{
    public readonly struct RoutedPointerDelta
    {
        public InputMode Mode { get; }
        public Vector2 Delta { get; }
        public RoutedPointerDelta(InputMode mode, Vector2 delta) { Mode = mode; Delta = delta; }
    }
}
