using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody))]
    public sealed class MovableWorldObject : MonoBehaviour, IWorldImpulseReceiver
    {
        [SerializeField] private string displayName;
        [SerializeField] private BoxCollider hull;
        [SerializeField] private bool manaInfused;
        [SerializeField] private bool looseInWind;
        private Rigidbody body;
        private MatterControlLease control;
        private Vector3 controlTarget;
        private float controlSpeed, controlAcceleration;

        public string DisplayName => displayName;
        public Vector3 Center => hull.bounds.center;
        public Bounds Bounds => hull.bounds;
        public float HalfHeight => hull.size.y * Mathf.Abs(hull.transform.lossyScale.y) * .5f;
        public float Speed => body ? body.linearVelocity.magnitude : 0;
        public bool Available => isActiveAndEnabled && body && !body.isKinematic;
        public bool IsControlled => control != null;
        public event Action<Vector3, float> Impacted;
        public bool AimHit(Ray ray, float range, out RaycastHit hit)
        {
            hit = default;
            return Available && hull.Raycast(ray, out hit, range);
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            if (!hull || hull.attachedRigidbody != body || string.IsNullOrWhiteSpace(displayName) || body.isKinematic)
                throw new InvalidOperationException("A movable world object needs a name, dynamic rigidbody and hull.");
            // Loose props can signal an approaching wind even after coming to rest.
            if (looseInWind) body.sleepThreshold = 0;
        }

        bool IWorldImpulseReceiver.TryReceiveImpulse(Vector3 impulse) => TryPush(impulse);

        public bool CanReceiveWind => Available && !IsControlled && !body.IsSleeping();

        public void ApplyWind(Vector3 wind, float drag, float seconds)
        {
            Vector3 size = hull.bounds.size;
            Vector3 direction = wind.normalized;
            float area = size.y * (Mathf.Abs(direction.x) * size.z + Mathf.Abs(direction.z) * size.x);
            TryPush(WindLoad.DragForce(wind, area, drag) * seconds);
        }

        public bool TryPush(Vector3 impulse)
        {
            if (!Available || control != null || !Finite(impulse)) return false;
            body.AddForce(impulse, ForceMode.Impulse);
            return true;
        }

        public bool TryClaim(int actorId, float maximumMass, out MatterControlLease lease)
        {
            lease = null;
            if (actorId <= 0 || !Available || !manaInfused || !float.IsFinite(maximumMass) ||
                body.mass > maximumMass || control != null) return false;
            lease = control = new MatterControlLease(this, actorId);
            return true;
        }

        internal bool Drive(MatterControlLease lease, Vector3 target, float speed, float acceleration)
        {
            if (control != lease || !Available || !Finite(target)) return false;
            controlTarget = target;
            controlSpeed = speed;
            controlAcceleration = acceleration;
            return true;
        }

        internal bool Owns(MatterControlLease lease) => lease == control && Available;
        internal void Release(MatterControlLease lease)
        {
            if (lease != control) return;
            control = null;
            controlSpeed = 0;
        }
        private void FixedUpdate()
        {
            if (control == null || controlSpeed <= 0 || !Available) return;
            Vector3 desired = Vector3.ClampMagnitude((controlTarget - body.position) * 4, controlSpeed);
            Vector3 correction = Vector3.ClampMagnitude(desired - body.linearVelocity, controlAcceleration * Time.fixedDeltaTime);
            body.AddForce(correction, ForceMode.VelocityChange);
        }
        private void OnDisable() => control?.Dispose();
        private void OnCollisionEnter(Collision collision)
        {
            if (collision.contactCount != 0) Impacted?.Invoke(collision.GetContact(0).point, collision.relativeVelocity.magnitude);
        }

        private static bool Finite(Vector3 vector) =>
            float.IsFinite(vector.x) && float.IsFinite(vector.y) && float.IsFinite(vector.z);
    }
}
