using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    [DisallowMultipleComponent, RequireComponent(typeof(CapsuleCollider))]
    public sealed class ToppleableObject : MonoBehaviour
    {
        [SerializeField] private Transform visualPivot;
        [SerializeField, Min(.1f)] private float requiredImpulse = 80;
        [SerializeField, Min(.1f)] private float reach = 4;
        [SerializeField, Min(.05f)] private float fallSeconds = .48f;

        private readonly Collider[] contacts = new Collider[24];
        private CapsuleCollider hull;
        private Quaternion visualRest, visualStart;
        private float animationAge;
        public bool HasToppled { get; private set; }

        private void Awake()
        {
            hull = GetComponent<CapsuleCollider>();
            if (visualPivot) visualRest = visualPivot.localRotation;
            enabled = false;
        }

        public bool TryTopple(Vector3 impulse, Func<Vector3, Vector3?> supportAt, LayerMask blockers)
        {
            var flat = Vector3.ProjectOnPlane(impulse, Vector3.up);
            if (HasToppled || !gameObject.activeInHierarchy || !hull || !float.IsFinite(flat.sqrMagnitude) ||
                flat.sqrMagnitude < requiredImpulse * requiredImpulse)
                return false;

            // Try both sides of the impact so the falling object can clear the approach.
            Vector3 heading = flat.normalized;
            return TryFall(Quaternion.AngleAxis(82, Vector3.up) * heading, supportAt, blockers) ||
                TryFall(Quaternion.AngleAxis(-82, Vector3.up) * heading, supportAt, blockers);
        }

        private bool TryFall(Vector3 heading, Func<Vector3, Vector3?> supportAt, LayerMask blockers)
        {
            var root = transform.position;
            if (supportAt(root + heading * (reach * Mathf.Abs(transform.lossyScale.y))) is not Vector3 ground) return false;
            float radius = hull.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
            var end = ground + Vector3.up * (radius + .14f);
            var span = end - root;
            float angle = Vector3.Angle(Vector3.up, span);
            if (angle < 67 || angle > 110) return false;
            int count = UnityEngine.Physics.OverlapCapsuleNonAlloc(root + span.normalized * radius, end,
                radius + .08f, contacts, blockers, QueryTriggerInteraction.Ignore);
            if (count == contacts.Length) { Array.Clear(contacts, 0, count); return false; }
            bool clear = true;
            for (int i = 0; i < count; ++i)
                if (contacts[i] != hull && contacts[i] is not TerrainCollider) clear = false;
            Array.Clear(contacts, 0, count);
            var middle = (root + end) * .5f;
            if (!clear || supportAt(middle) is not Vector3 middleGround || middleGround.y > middle.y + .15f) return false;

            var rotation = Quaternion.LookRotation(heading) * Quaternion.Euler(angle, 0, 0);
            Quaternion before = visualPivot ? visualPivot.rotation : Quaternion.identity;
            RestoreFall(rotation);
            if (visualPivot)
            {
                visualPivot.rotation = before;
                visualStart = visualPivot.localRotation;
                animationAge = 0;
                enabled = true;
            }
            return true;
        }

        public void RestoreFall(Quaternion rotation)
        {
            HasToppled = true;
            transform.rotation = rotation;
            UnityEngine.Physics.SyncTransforms();
        }

        private void Update()
        {
            animationAge += Time.deltaTime;
            float progress = Mathf.Clamp01(animationAge / fallSeconds);
            visualPivot.localRotation = Quaternion.Slerp(visualStart, visualRest, progress * progress);
            if (progress >= 1) enabled = false;
        }

        private void OnDisable()
        {
            if (visualPivot) visualPivot.localRotation = visualRest;
        }
    }
}
