using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Physics;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    internal sealed class IlluminationInfluence : IWorldInfluence
    {
        private readonly EnvironmentWorldHost host;
        private readonly float radius, strength, seconds;
        private readonly ActorPhysicsQuery targets = new(null, ~0);
        private readonly HashSet<IElementalReactive> notified = new();
        private float untilStamp;
        public bool IsActive { get; private set; } = true;

        internal IlluminationInfluence(EnvironmentWorldHost host, float radius, float strength, float seconds)
        {
            this.host = host;
            this.radius = radius;
            this.strength = strength;
            this.seconds = seconds;
        }

        public bool Apply(Vector3 from, Vector3 to, double elapsedSeconds)
        {
            if (!IsActive || !host.Ready) return false;
            float length = Vector3.Distance(from, to);
            if (length <= .0001f) return true;
            while (untilStamp <= length)
            {
                Vector3 stampAt = Vector3.LerpUnclamped(from, to, untilStamp / length);
                host.StampLight(stampAt, radius, strength, seconds);
                NotifyActors(stampAt);
                untilStamp += radius;
            }
            untilStamp -= length;
            return true;
        }

        private void NotifyActors(Vector3 center)
        {
            int count = targets.OverlapCapsule(center, center, radius, out var colliders, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var collider = colliders[i];
                if (!collider) continue;
                var reactive = collider.GetComponentInParent<IElementalReactive>();
                if (reactive == null || !notified.Add(reactive)) continue;
                reactive.ApplyIllumination(strength, center);
            }
        }

        public void Dispose()
        {
            notified.Clear();
            IsActive = false;
        }
    }
}
