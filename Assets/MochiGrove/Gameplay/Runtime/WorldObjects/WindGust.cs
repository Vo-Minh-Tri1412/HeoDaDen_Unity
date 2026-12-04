using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    internal struct WindGust
    {
        internal Vector3 From, To, Direction;
        internal float Radius, Speed, Falloff;
        internal double Started;
        internal Transform ExcludedBody;

        internal Vector3 Sample(Vector3 point, double seconds, float duration, LayerMask blockers, Transform receiver)
        {
            if (receiver && receiver == ExcludedBody) return Vector3.zero;
            Vector3 span = To - From;
            float along = span.sqrMagnitude > .000001f
                ? Mathf.Clamp01(Vector3.Dot(point - From, span) / span.sqrMagnitude) : 0;
            Vector3 offset = point - (From + along * span);
            float distanceSquared = offset.sqrMagnitude;
            if (distanceSquared >= Radius * Radius) return Vector3.zero;
            float fraction = Mathf.Clamp01((float)((seconds - Started) / duration));
            float spatial = Mathf.Pow(1 - Mathf.Sqrt(distanceSquared) / Radius, Falloff);
            Vector3 direction = Direction;
            if (direction == Vector3.zero)
            {
                offset.y = 0;
                direction = offset.normalized;
            }
            bool blocked = UnityEngine.Physics.Linecast(From + along * span, point, out var hit, blockers,
                QueryTriggerInteraction.Ignore) && (!receiver || !hit.collider.transform.IsChildOf(receiver));
            return fraction < 1 && !blocked
                ? direction * (Speed * spatial * (1 - fraction * fraction))
                : Vector3.zero;
        }
    }
}
