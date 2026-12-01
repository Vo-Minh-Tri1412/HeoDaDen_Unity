using System;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    /// <summary>Marks any scene or prefab object that participates lazily in systemic elemental reactions.</summary>
    [DisallowMultipleComponent]
    public sealed class ReactiveMatter : MonoBehaviour
    {
        [SerializeField] private ReactiveMaterialProfile profile;
        [SerializeField] private Collider volumeCollider;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform effectAnchor;
        [SerializeField] private bool permanentBinding;

        public ReactiveMaterialProfile Profile => profile;
        public Collider VolumeCollider => volumeCollider ? volumeCollider : GetComponent<Collider>();
        public Transform VisualRoot => visualRoot ? visualRoot : transform;
        public Transform EffectAnchor => effectAnchor ? effectAnchor : transform;
        public bool PermanentBinding => permanentBinding;

        public MatterState CurrentState { get; internal set; } = MatterState.Normal;
        public bool IsBurning => CurrentState == MatterState.Burning;
        public bool IsSpent => CurrentState == MatterState.Charred || CurrentState == MatterState.Melted;
        public float Wetness { get; internal set; }
        public float RemainingBurnSeconds { get; internal set; }
        public double LastCelsius { get; internal set; } = 20;
        public Vector3? ContactPoint { get; internal set; }
        internal float IdleSeconds { get; set; }
        internal bool IsBound { get; set; }
        internal EnvironmentBody RuntimeBody { get; set; }
        internal MatterStateDriver Driver { get; set; }
        internal Guid ResolvedGuid { get; set; }

        public void Configure(ReactiveMaterialProfile materialProfile, Collider collider, Transform visual,
            Transform anchor, bool permanent = false)
        {
            profile = materialProfile;
            volumeCollider = collider;
            visualRoot = visual;
            effectAnchor = anchor;
            permanentBinding = permanent;
        }

        public void RememberContact(Vector3 point, Vector3 normal)
        {
            if (CurrentState == MatterState.Charred || CurrentState == MatterState.Burning) return;
            float offset = VolumeCollider is CapsuleCollider c ? Mathf.Max(0.28f, c.radius * 0.85f) : 0.15f;
            ContactPoint = point + normal * offset;
        }
    }
}
