using UnityEngine;
namespace MochiGrove.Gameplay.Runtime.Movement
{
    public readonly struct MotorCommand
    {
        public Vector3 Direction { get; }
        public Vector3 Facing { get; }
        public bool Sprint { get; }
        public bool Jump { get; }
        public bool LockHorizontal { get; }
        public bool Freeze { get; }
        public Vector3 ActionDisplacement { get; }
        public MotorCommand(Vector3 direction, Vector3 facing, bool sprint, bool jump, bool lockHorizontal, bool freeze,
            Vector3 actionDisplacement = default)
        {
            Direction = direction; Facing = facing; Sprint = sprint; Jump = jump;
            LockHorizontal = lockHorizontal; Freeze = freeze; ActionDisplacement = actionDisplacement;
        }
    }
}
