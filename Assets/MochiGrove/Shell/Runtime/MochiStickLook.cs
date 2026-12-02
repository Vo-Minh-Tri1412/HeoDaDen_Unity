using UnityEngine;
using UnityEngine.InputSystem;

namespace MochiGrove.Shell.Runtime
{
    public sealed class MochiStickLook : InputProcessor<Vector2>
    {
        // ThirdPersonView consumes mouse-like deltas at 0.12 degrees/unit. At full tilt,
        // 1500 units/second provides a 180-degree/second turn at the default sensitivity.
        public override Vector2 Process(Vector2 value, InputControl control) =>
            value * (1500 * Mathf.Min(Time.unscaledDeltaTime, .04f));
    }
}
