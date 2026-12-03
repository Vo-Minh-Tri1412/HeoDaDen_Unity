using MochiGrove.Gameplay.Runtime.Actions;
namespace MochiGrove.Gameplay.Runtime.Presentation
{
    public readonly struct CharacterPose
    {
        public float Movement { get; }
        public bool Grounded { get; }
        public ActionKind Action { get; }
        public float MotionProgress { get; }
        public float ExitBlend { get; }
        public float HorizontalSpeed { get; }
        public bool Rising { get; }
        public CharacterPose(float movement, bool grounded, ActionKind action, float motionProgress, float exitBlend,
            float horizontalSpeed = 0, bool rising = true)
        {
            Movement = movement; Grounded = grounded; Action = action; MotionProgress = motionProgress;
            ExitBlend = exitBlend; HorizontalSpeed = horizontalSpeed; Rising = rising;
        }
    }
}
