using System;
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
        private Transform target;
        private float yaw;
        private float pitch = 10;
        private long version;
        private bool frozen;
        private bool priorBrainEnabled;
        public Transform Target => target;
        public Camera Camera => view;
        public bool IsFrozen => frozen;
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
            if (brain != null)
            {
                brain.enabled = priorBrainEnabled;
            }
        }

        private void LateUpdate() { if (!frozen && target != null) UpdatePivot(); }
        private void UpdatePivot() { pivot.position = target.position; pivot.rotation = Quaternion.Euler(pitch, yaw, 0); }
        private void OnDisable() { ReleaseFreeze(version); }
    }
}
