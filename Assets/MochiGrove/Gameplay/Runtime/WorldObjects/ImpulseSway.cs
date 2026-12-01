using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    [DisallowMultipleComponent]
    public sealed class ImpulseSway : MonoBehaviour, IWorldImpulseReceiver
    {
        [SerializeField] private Transform visual;
        [SerializeField, Min(0.01f)] private float impulsePerDegree = 5;
        [SerializeField, Min(0.1f)] private float maximumDegrees = 10;
        [SerializeField, Min(0.1f)] private float seconds = 1.1f;

        private Quaternion rest;
        private Vector3 axis;
        private float age, degrees;
        public bool IsSwaying => enabled && degrees > 0;

        private void Awake()
        {
            if (visual) rest = visual.localRotation;
            enabled = false;
        }

        public bool TryReceiveImpulse(Vector3 impulse)
        {
            if (!visual || !visual.gameObject.activeInHierarchy || !gameObject.activeInHierarchy ||
                !float.IsFinite(impulse.sqrMagnitude) || impulse.sqrMagnitude < 0.0001f) return false;
            var cross = Vector3.Cross(Vector3.up, impulse);
            if (cross.sqrMagnitude < 0.0001f) return false;
            axis = visual.parent.InverseTransformDirection(cross.normalized);
            degrees = Mathf.Min(maximumDegrees, cross.magnitude / impulsePerDegree);
            age = 0;
            enabled = true;
            return true;
        }

        private void Update()
        {
            age += Time.deltaTime;
            float progress = age / seconds;
            if (progress >= 1) { enabled = false; return; }
            float decay = 1 - progress;
            visual.localRotation = Quaternion.AngleAxis(Mathf.Sin(progress * 10) * decay * decay * degrees, axis) * rest;
        }

        private void OnDisable()
        {
            degrees = 0;
            if (visual) visual.localRotation = rest;
        }
    }
}
