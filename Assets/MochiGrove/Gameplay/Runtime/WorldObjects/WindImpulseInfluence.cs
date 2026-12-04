using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Physics;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    internal sealed class WindImpulseInfluence : IWorldInfluence
    {
        private readonly float radius, impulse;
        private readonly LayerMask occluders;
        private readonly IWorldMatterActivator activator;
        private readonly ActorPhysicsQuery targets;
        private readonly WorldWind wind;
        private readonly HashSet<IWorldImpulseReceiver> affected = new();
        private readonly HashSet<IElementalReactive> pushedActors = new();
        private readonly HashSet<Rigidbody> pushedBodies = new();

        public bool IsActive { get; private set; } = true;

        internal WindImpulseInfluence(float radius, float impulse, LayerMask targetLayers, LayerMask occluders,
            IWorldMatterActivator activator = null, WorldWind wind = null)
        {
            this.radius = radius;
            this.impulse = impulse;
            this.occluders = occluders;
            this.activator = activator;
            this.wind = wind;
            targets = new ActorPhysicsQuery(null, targetLayers);
        }

        public bool Apply(Vector3 from, Vector3 to, double elapsedSeconds)
        {
            if (!IsActive) return false;
            Vector3 span = to - from;
            Vector3 heading = Vector3.ProjectOnPlane(span, Vector3.up);
            if (heading.sqrMagnitude < .000001f) return true;
            if (wind != null)
            {
                wind.AddGust(from, to, heading, radius, impulse, .45f);
                return true;
            }
            if (activator != null)
            {
                var swept = new Bounds(from, Vector3.zero);
                swept.Encapsulate(to);
                swept.Expand(radius * 2f);
                activator.ActivateMatter(swept);
            }
            Vector3 push = WindLoad.DragForce(heading.normalized * Mathf.Sqrt(impulse), 1, 1);
            float spanLengthSquared = span.sqrMagnitude;
            int count = targets.OverlapCapsule(from, to, radius, out var colliders, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var collider = colliders[i];
                if (!collider) continue;
                var reactive = collider.GetComponentInParent<IElementalReactive>();
                if (reactive is Component actorComponent && !pushedActors.Contains(reactive) &&
                    !IsOccluded(collider, actorComponent.transform, from, span, spanLengthSquared))
                {
                    reactive.ApplyWindPush(push);
                    pushedActors.Add(reactive);
                }
                var target = collider.GetComponentInParent<IWorldImpulseReceiver>();
                var body = target == null ? collider.attachedRigidbody : null;
                if (target is Component receiver)
                {
                    if (affected.Contains(target) || IsOccluded(collider, receiver.transform, from, span, spanLengthSquared))
                        continue;
                    if (target.TryReceiveImpulse(push)) affected.Add(target);
                }
                else if (body && !body.isKinematic && !pushedBodies.Contains(body) &&
                    !IsOccluded(collider, body.transform, from, span, spanLengthSquared))
                {
                    body.AddForce(push * .2f, ForceMode.Impulse);
                    pushedBodies.Add(body);
                }
            }
            return true;
        }

        private bool IsOccluded(Collider collider, Transform root, Vector3 from, Vector3 span, float spanLengthSquared)
        {
            float along = Mathf.Clamp01(Vector3.Dot(collider.bounds.center - from, span) / spanLengthSquared);
            Vector3 origin = from + span * along;
            Vector3 surface = collider.ClosestPoint(origin);
            return UnityEngine.Physics.Linecast(origin, surface, out var obstacle, occluders,
                QueryTriggerInteraction.Ignore) && !obstacle.collider.transform.IsChildOf(root);
        }

        public void Dispose()
        {
            IsActive = false;
            affected.Clear();
            pushedActors.Clear();
            pushedBodies.Clear();
        }
    }
}
