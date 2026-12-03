namespace MochiGrove.Gameplay.Runtime.Input.Burst
{
    /// <summary>One resolved input sample, shared by Gameplay and Mission after slot/context processing.</summary>
    public readonly struct BurstInputFrame
    {
        public readonly long TimeMicroseconds;
        public readonly int BindingContextRevision;
        public readonly string ElementId;
        public readonly bool Enabled, Modifier, DrawHeld, InteractHeld, DrawPressed, DrawReleased,
            InteractPressed, DedicatedHeld, DedicatedPressed;

        public BurstInputFrame(long timeMicroseconds, int bindingContextRevision, string elementId, bool enabled,
            bool modifier, bool drawHeld, bool interactHeld, bool drawPressed, bool drawReleased,
            bool interactPressed, bool dedicatedHeld = false, bool dedicatedPressed = false)
        {
            TimeMicroseconds = timeMicroseconds;
            BindingContextRevision = bindingContextRevision;
            ElementId = elementId;
            Enabled = enabled;
            Modifier = modifier;
            DrawHeld = drawHeld;
            InteractHeld = interactHeld;
            DrawPressed = drawPressed;
            DrawReleased = drawReleased;
            InteractPressed = interactPressed;
            DedicatedHeld = dedicatedHeld;
            DedicatedPressed = dedicatedPressed;
        }
    }
}
