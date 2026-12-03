using System;
using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;
namespace MochiGrove.Gameplay.Runtime.Movement
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class CharacterMotor : MonoBehaviour
    {
        [SerializeField] private CharacterController controller;
        private MovementSettings settings;
        private IMovementGate gate;
        private Vector3 horizontal;
        private float vertical;
        private float speedMultiplier = 1;
        private float statusMultiplier = 1;
        private float EffectiveMultiplier => speedMultiplier * statusMultiplier;
        public bool Grounded => controller != null && controller.isGrounded;
        internal bool Rising => vertical > 0;
        public float HorizontalSpeed { get; private set; }
        public Vector3 LocalVelocity { get; private set; }
        public float RunBlend => settings.Run > 0 ? Mathf.Clamp01(HorizontalSpeed / (settings.Run * EffectiveMultiplier)) : 0;
        public CharacterController Controller => controller;

        public void Initialize(MovementSettings profile, IMovementGate movementGate)
        {
            if (controller == null || profile.Run <= 0 || movementGate == null) throw new InvalidOperationException("Motor bindings/profile/gate are required.");
            settings = profile; gate = movementGate; ResetVelocity();
        }

        public void ResetVelocity()
        {
            horizontal = Vector3.zero;
            vertical = 0;
            HorizontalSpeed = 0;
            LocalVelocity = Vector3.zero;
        }

        public void SetSpeedMultiplier(float multiplier)
        {
            if (!float.IsFinite(multiplier) || multiplier <= 0) throw new ArgumentOutOfRangeException(nameof(multiplier));
            speedMultiplier = multiplier;
        }

        public void SetStatusMultiplier(float multiplier)
        {
            if (!float.IsFinite(multiplier) || multiplier <= 0 || multiplier > 1)
                throw new ArgumentOutOfRangeException(nameof(multiplier));
            statusMultiplier = multiplier;
        }

        public void Step(MotorCommand command)
        {
            if (gate == null || !controller.enabled || command.Freeze)
            {
                HorizontalSpeed = 0;
                LocalVelocity = Vector3.zero;
                return;
            }
            float dt = (float)SimulationClock.StepSeconds;
            Vector3 wish = command.Direction; wish.y = 0; wish = Vector3.ClampMagnitude(wish, 1);
            horizontal = command.LockHorizontal ? Vector3.zero : Vector3.MoveTowards(horizontal,
                wish * ((command.Sprint ? settings.Run : settings.Walk) * EffectiveMultiplier), settings.Acceleration * dt);
            Vector3 facing = command.Facing; facing.y = 0;
            if (!command.LockHorizontal && facing.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(facing), settings.TurnSpeed * dt);
            if (Grounded && vertical < 0) vertical = -2;
            if (command.Jump && Grounded && !command.LockHorizontal) vertical = settings.Jump;
            vertical -= settings.Gravity * dt;
            Vector3 movement = horizontal * dt + command.ActionDisplacement * statusMultiplier;
            if (!gate.CanEnter(transform.position + movement)) { movement = Vector3.zero; horizontal = Vector3.zero; }
            Vector3 before = transform.position;
            var collisions = controller.Move(movement + Vector3.up * (vertical * dt));
            if ((collisions & CollisionFlags.Above) != 0 && vertical > 0) vertical = 0;
            Vector3 displacement = transform.position - before; displacement.y = 0;
            HorizontalSpeed = displacement.magnitude / dt;
            LocalVelocity = transform.InverseTransformDirection(displacement / dt);
        }
    }
}
