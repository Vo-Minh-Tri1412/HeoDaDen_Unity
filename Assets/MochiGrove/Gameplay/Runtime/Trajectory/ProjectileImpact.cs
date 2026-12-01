using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Trajectory
{
    public readonly struct ProjectileImpact
    {
        public Collider Collider { get; }
        public Vector3 Point { get; }
        public Vector3 Normal { get; }
        public bool SuppressDefaultPresentation { get; }
        public string AbilityId { get; }
        public GameObject VisualPrefab { get; }
        public ProjectileImpact(Collider collider, Vector3 point, Vector3 normal, bool suppressDefaultPresentation = false,
            string abilityId = null, GameObject visualPrefab = null)
        {
            Collider = collider; Point = point; Normal = normal;
            SuppressDefaultPresentation = suppressDefaultPresentation;
            AbilityId = abilityId;
            VisualPrefab = visualPrefab;
        }
    }
}
