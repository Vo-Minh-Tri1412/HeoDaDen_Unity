using System;
using MochiGrove.Gameplay.Runtime.Feedback;
using MochiGrove.Gameplay.Runtime.Trajectory;
using Unity.Cinemachine;
using UnityEngine;
namespace MochiGrove.Gameplay.Runtime.View
{
    [DefaultExecutionOrder(-50)]
    public sealed class ThirdPersonView : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private CinemachineBrain brain;
        [SerializeField] private CinemachineCamera freeCamera;
        [SerializeField] private CinemachineCamera aimCamera;
        [SerializeField] private Transform pivot;
        [SerializeField] private float mouseDegreesPerUnit = 0.12f;
        [SerializeField] private float minimumPitch = -70;
        [SerializeField] private float maximumPitch = 75;
        [SerializeField, Range(60, 95)] private float baseFieldOfView = 70;
        [SerializeField] private bool sandboxFeel;
        private CinemachineThirdPersonFollow freeFollow;
        private Vector3 freeDamping;
        private float fovOffset, fovFrom, fovTarget, fovElapsed;
        private float dip, dipElapsed, dodgeUntil;
        private Transform target;
        private float yaw;
        private float pitch = 10;
        private long version;
        private bool frozen;
        private bool priorBrainEnabled;
        public Transform Target => target;
        public Camera Camera => view;
        public bool IsFrozen => frozen;
        public int LastCaptureReleaseFrame { get; private set; } = -1;
        public bool IsAiming => aimCamera.isActiveAndEnabled;
        public Vector3 Forward => view.transform.forward;
        public Vector3 Right => view.transform.right;

        public void Validate()
        {
            if (view == null || brain == null || freeCamera == null || aimCamera == null || pivot == null ||
                !float.IsFinite(mouseDegreesPerUnit) || mouseDegreesPerUnit <= 0 || !float.IsFinite(minimumPitch) || !float.IsFinite(maximumPitch) ||
                minimumPitch < -89 || maximumPitch > 89 || minimumPitch >= maximumPitch)
                throw new InvalidOperationException("Third-person view bindings/settings are invalid.");
        }

        public void BindTarget(Transform next, bool snap)
        {
            Validate();
            if (next == null || frozen) throw new InvalidOperationException("Cancel view capture before rebinding a target.");
            Vector3 previousPosition = pivot.position;
            target = next;
            dip = dipElapsed = dodgeUntil = 0;
            UpdatePivot();
            Vector3 warp = pivot.position - previousPosition;
            freeCamera.OnTargetObjectWarped(pivot, warp); aimCamera.OnTargetObjectWarped(pivot, warp);
            if (snap)
            {
                freeCamera.PreviousStateIsValid = false; aimCamera.PreviousStateIsValid = false;
            }
        }

        public void Rotate(Vector2 delta)
        {
            if (frozen) return;
            yaw = Mathf.Repeat(yaw + delta.x * mouseDegreesPerUnit, 360);
            pitch = Mathf.Clamp(pitch - delta.y * mouseDegreesPerUnit, minimumPitch, maximumPitch);
        }

        public void AlignHeading(Vector3 direction)
        {
            if (frozen || !float.IsFinite(direction.x) || !float.IsFinite(direction.z) ||
                direction.x * direction.x + direction.z * direction.z < .000001f) return;
            yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        }

        public void SetAiming(bool aiming)
        {
            if (frozen) return;
            freeCamera.enabled = !aiming; aimCamera.enabled = aiming;
        }

        public void SetBaseFieldOfView(float degrees) => baseFieldOfView = Mathf.Clamp(degrees, 60, 95);

        public void UpdateMovementFeel(bool sprinting, bool galloping)
        {
            float next = galloping ? 9 : sprinting ? 6 : 0;
            if (fovTarget == next) return;
            fovTarget = next;
            fovFrom = fovOffset;
            fovElapsed = 0;
        }

        public void ReceiveMovementFeedback(CombatFeedbackEvent feedback)
        {
            if (!sandboxFeel || frozen) return;
            if (feedback.Kind == FeedbackKind.Land)
            {
                dip = feedback.Heavy ? -.18f : -.08f;
                dipElapsed = 0;
            }
            else if (feedback.Kind == FeedbackKind.Dodge) dodgeUntil = Time.unscaledTime + .18f;
        }

        public CameraSnapshot Capture() => new CameraSnapshot(view.transform.position, view.transform.rotation, view.fieldOfView, view.aspect);

        public CameraFreezeLease Freeze()
        {
            Validate();
            if (frozen) throw new InvalidOperationException("The camera is already captured.");
            frozen = true; priorBrainEnabled = brain.enabled; brain.enabled = false;
            return new CameraFreezeLease(this, ++version, Capture(), view.pixelWidth, view.pixelHeight);
        }

        internal void ReleaseFreeze(long ticket)
        {
            if (!frozen || ticket != version) return;
            frozen = false;
            LastCaptureReleaseFrame = Time.frameCount;
            if (brain != null)
            {
                brain.enabled = priorBrainEnabled;
            }
        }

        private void LateUpdate()
        {
            if (frozen || !target) return;
            if (sandboxFeel)
            {
                float dt = Time.unscaledDeltaTime;
                float duration = fovTarget > fovFrom ? (fovTarget > 6 ? .28f : .26f) : .32f;
                fovElapsed = Mathf.Min(duration, fovElapsed + dt);
                fovOffset = Mathf.Lerp(fovFrom, fovTarget, 1 - Mathf.Pow(1 - fovElapsed / duration, 3));
                freeCamera.Lens.FieldOfView = baseFieldOfView + fovOffset;
                aimCamera.Lens.FieldOfView = baseFieldOfView - 18;
                if (!freeFollow && freeCamera.TryGetComponent(out freeFollow)) freeDamping = freeFollow.Damping;
                if (freeFollow)
                    freeFollow.Damping = freeDamping + (Time.unscaledTime < dodgeUntil ? new Vector3(.08f, 0, .08f) : Vector3.zero);
            }
            UpdatePivot();
            dipElapsed = Mathf.Min(.22f, dipElapsed + Time.unscaledDeltaTime);
        }

        private void UpdatePivot()
        {
            float remaining = 1 - dipElapsed / .22f;
            float offset = dip * remaining * remaining * (2.70158f * remaining - 1.70158f);
            pivot.SetPositionAndRotation(target.position + Vector3.up * offset, Quaternion.Euler(pitch, yaw, 0));
        }
        private void OnDisable() { ReleaseFreeze(version); }
    }
}
