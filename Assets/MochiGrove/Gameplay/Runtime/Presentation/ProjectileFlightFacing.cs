using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Presentation
{
    // Drives a visual child only. The launcher remains the source of projectile position.
    public sealed class ProjectileFlightFacing : MonoBehaviour
    {
        [SerializeField] private Transform flightSource;

        private Vector3 previousPosition;
        private Quaternion restRotation;

        private void Awake() => restRotation = transform.localRotation;

        private void OnEnable()
        {
            transform.localRotation = restRotation;
            previousPosition = flightSource.position;
        }

        private void LateUpdate()
        {
            Vector3 position = flightSource.position;
            Vector3 movement = position - previousPosition;
            if (movement.sqrMagnitude < 0.000001f)
                return;

            previousPosition = position;
            transform.rotation = Quaternion.FromToRotation(flightSource.forward, movement) *
                                 flightSource.rotation * restRotation;
        }
    }
}
