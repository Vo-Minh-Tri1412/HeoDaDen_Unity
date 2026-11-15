using UnityEngine;
using UnityEngine.InputSystem;

namespace MochiGrove.World.Runtime
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class WorldExplorer : MonoBehaviour
    {
        [SerializeField] private WorldStreamer streamer;
        [SerializeField] private Transform view;
        [SerializeField] private CharacterController controller;
        [SerializeField] private float walkingSpeed = 6;
        [SerializeField] private float flyingSpeed = 150;
        [SerializeField] private float boostMultiplier = 4;
        [SerializeField] private float mouseSensitivity = 0.12f;
        private float pitch;
        private float verticalSpeed;
        public bool IsFlying { get; private set; }
        public bool ControlsEnabled { get; set; }

        public void Configure(WorldStreamer world, Transform cameraTransform, CharacterController capsule)
        { streamer = world; view = cameraTransform; controller = capsule; }

        public void BeginWalking()
        {
            IsFlying = false;
            verticalSpeed = 0;
            controller.enabled = true;
            ControlsEnabled = true;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (!ControlsEnabled || keyboard == null || streamer.IsTransitioning || streamer.LastError != null ||
                !streamer.IsReadyAt(transform.position)) return;
            if (keyboard.fKey.wasPressedThisFrame)
            {
                IsFlying = !IsFlying;
                controller.enabled = !IsFlying;
                verticalSpeed = 0;
            }
            if (mouse != null && mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
                transform.Rotate(Vector3.up, delta.x, Space.World);
                pitch = Mathf.Clamp(pitch - delta.y, -85, 85);
                view.localRotation = Quaternion.Euler(pitch, 0, 0);
            }
            float x = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
            float z = (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
            Vector3 direction = Vector3.ClampMagnitude(transform.right * x + transform.forward * z, 1);
            float boost = keyboard.leftShiftKey.isPressed ? boostMultiplier : 1;
            if (IsFlying)
            {
                float up = (keyboard.eKey.isPressed ? 1 : 0) - (keyboard.qKey.isPressed ? 1 : 0);
                Vector3 movement = (direction + Vector3.up * up) * (flyingSpeed * boost * Time.deltaTime);
                if (streamer.IsReadyAt(transform.position + movement)) transform.position += movement;
            }
            else
            {
                if (controller.isGrounded) verticalSpeed = -2;
                if (controller.isGrounded && keyboard.spaceKey.wasPressedThisFrame) verticalSpeed = 6;
                verticalSpeed += Physics.gravity.y * Time.deltaTime;
                Vector3 horizontal = direction * (walkingSpeed * boost * Time.deltaTime);
                if (!streamer.IsReadyAt(transform.position + horizontal)) horizontal = Vector3.zero;
                controller.Move(horizontal + Vector3.up * (verticalSpeed * Time.deltaTime));
            }
        }
    }
}
