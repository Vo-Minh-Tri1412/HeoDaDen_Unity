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
        private readonly bool passThrough;
        private int next = 1;
        public Vector3 Position { get; private set; }
        public bool Completed { get; private set; }

        public TrajectorySweep(ActorPhysicsQuery physics, TrajectorySnapshot trajectory, float collisionRadius, float collisionSkin,
            bool passesThrough = false)
        {
            query = physics ?? throw new ArgumentNullException(nameof(physics));
            path = trajectory ?? throw new ArgumentNullException(nameof(trajectory));
            if (!float.IsFinite(collisionRadius) || collisionRadius <= 0 || !float.IsFinite(collisionSkin) || collisionSkin < 0)
                throw new ArgumentException("Invalid projectile collision volume.");
            radius = collisionRadius; skin = collisionSkin; passThrough = passesThrough; Position = path[0];
        }

        public bool Advance(float distance, out ProjectileImpact impact) => Advance(distance, null, out impact);

        public bool Advance(float distance, IPathSegmentObserver observer, out ProjectileImpact impact)
        {
            impact = default;
            if (!float.IsFinite(distance) || distance < 0) throw new ArgumentOutOfRangeException(nameof(distance));
            if (Completed) return false;
            // A moving obstacle may enter the projectile between two simulation ticks.
            if (!passThrough && query.TryOverlap(Position, radius, out var overlap))
            {
                impact = new ProjectileImpact(overlap, overlap.ClosestPoint(Position), Vector3.up);
                Completed = true; return true;
            }
            while (distance > 1e-6f && next < path.Count)
            {
                if (observer != null && !observer.IsActive) { Completed = true; return false; }
                Vector3 delta = path[next] - Position;
                float length = delta.magnitude;
                if (length < 1e-6f) { Position = path[next++]; continue; }
                float step = Mathf.Min(length, distance);
                Vector3 direction = delta / length;
                if (!passThrough && query.SphereCast(new Ray(Position, direction), radius, step, out var hit))
                {
                    Vector3 from = Position;
                    float travelled = Mathf.Max(0, hit.distance - skin);
                    Position += direction * travelled;
                    impact = new ProjectileImpact(hit.collider, hit.point, hit.normal);
                    Completed = true;
                    if (Position != from) observer?.Traversed(from, Position, Vector3.Distance(from, Position));
                    return true;
                }
                Vector3 previous = Position;
                Position += direction * step;
                distance -= step;
                if (step >= length - 1e-6f) Position = path[next++];
                observer?.Traversed(previous, Position, Vector3.Distance(previous, Position));
            }
            Completed = next >= path.Count;
            return false;
        }
    }
}
