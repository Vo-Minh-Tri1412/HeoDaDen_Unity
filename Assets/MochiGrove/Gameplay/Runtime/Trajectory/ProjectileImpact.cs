using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Trajectory
{
    public readonly struct ProjectileImpact
    {
        public Collider Collider { get; }
        public Vector3 Point { get; }
        public Vector3 Normal { get; }
        public ProjectileImpact(Collider collider, Vector3 point, Vector3 normal)
        { Collider = collider; Point = point; Normal = normal; }
    }
}
