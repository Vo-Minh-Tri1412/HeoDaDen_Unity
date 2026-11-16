using UnityEngine;
namespace MochiGrove.Gameplay.Runtime.Input
{
    public readonly struct GameplayInputFrame
    {
        public Vector2 Move { get; }
        public Vector2 Pointer { get; }
        public bool Attack { get; }
        public bool Aim { get; }
        public bool DrawPressed { get; }
        public bool DrawReleased { get; }
        public bool Jump { get; }
        public bool Sprint { get; }
        public bool Pause { get; }
        public GameplayInputFrame(Vector2 move, Vector2 pointer, bool attack, bool aim, bool drawPressed,
            bool drawReleased, bool jump, bool sprint, bool pause)
        { Move = move; Pointer = pointer; Attack = attack; Aim = aim; DrawPressed = drawPressed;
            DrawReleased = drawReleased; Jump = jump; Sprint = sprint; Pause = pause; }
    }
}
