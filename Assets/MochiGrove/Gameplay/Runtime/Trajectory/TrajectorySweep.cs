using System;
using MochiGrove.Gameplay.Runtime.Physics;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Trajectory
{
    public sealed class TrajectorySweep
    {
        private readonly ActorPhysicsQuery query;
        private readonly TrajectorySnapshot path;
        private readonly float radius;
        private readonly float skin;
        private int next = 1;
        public Vector3 Position { get; private set; }
        public bool Completed { get; private set; }

        public TrajectorySweep(ActorPhysicsQuery physics, TrajectorySnapshot trajectory, float collisionRadius, float collisionSkin)
        {
            query = physics ?? throw new ArgumentNullException(nameof(physics));
            path = trajectory ?? throw new ArgumentNullException(nameof(trajectory));
            if (!float.IsFinite(collisionRadius) || collisionRadius <= 0 || !float.IsFinite(collisionSkin) || collisionSkin < 0)
                throw new ArgumentException("Invalid projectile collision volume.");
            radius = collisionRadius; skin = collisionSkin; Position = path[0];
        }

        public bool Advance(float distance, out ProjectileImpact impact)
        {
            impact = default;
            if (!float.IsFinite(distance) || distance < 0) throw new ArgumentOutOfRangeException(nameof(distance));
            if (Completed) return false;
            // A moving obstacle may enter the projectile between two simulation ticks.
            if (query.TryOverlap(Position, radius, out var overlap))
            {
                impact = new ProjectileImpact(overlap, overlap.ClosestPoint(Position), Vector3.up);
                Completed = true; return true;
            }
            while (distance > 1e-6f && next < path.Count)
            {
                Vector3 delta = path[next] - Position;
                float length = delta.magnitude;
                if (length < 1e-6f) { Position = path[next++]; continue; }
                float step = Mathf.Min(length, distance);
                Vector3 direction = delta / length;
                if (query.SphereCast(new Ray(Position, direction), radius, step, out var hit))
                {
                    Position += direction * Mathf.Max(0, hit.distance - skin);
                    impact = new ProjectileImpact(hit.collider, hit.point, hit.normal);
                    Completed = true; return true;
                }
                Position += direction * step;
                distance -= step;
                if (step >= length - 1e-6f) Position = path[next++];
            }
            Completed = next >= path.Count;
            return false;
        }
    }
}
