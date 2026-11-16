using UnityEngine;
namespace MochiGrove.Gameplay.Runtime.Movement
{
    [CreateAssetMenu(menuName = "MochiGrove/Gameplay/Movement Profile")]
    public sealed class CharacterMovementProfile : ScriptableObject
    {
        [SerializeField, Min(0.1f)] private float walkMetresPerSecond = 3;
        [SerializeField, Min(0.1f)] private float runMetresPerSecond = 6;
        [SerializeField, Min(0.1f)] private float acceleration = 20;
        [SerializeField, Min(0.1f)] private float gravity = 9.81f;
        [SerializeField, Min(0.1f)] private float jumpSpeed = 5.5f;
        [SerializeField, Min(1)] private float turningDegreesPerSecond = 540;
        public MovementSettings Snapshot() => new MovementSettings(walkMetresPerSecond, runMetresPerSecond,
            acceleration, gravity, jumpSpeed, turningDegreesPerSecond);
    }
}
