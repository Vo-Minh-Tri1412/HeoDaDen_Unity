using System;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Abilities
{
    [CreateAssetMenu(menuName = "MochiGrove/Gameplay/Projectile Ability")]
    public sealed class ProjectileAbilityDefinition : ScriptableObject
    {
        [SerializeField] private string stableId = "ice-drawn-v1";
        [SerializeField] private GameObject visualPrefab;
        [SerializeField, Min(0)] private float damage = 25;
        [SerializeField, Min(0)] private float manaCost = 20;
        [SerializeField, Min(0)] private float cooldownSeconds = 0.75f;
        [SerializeField, Min(0.02f)] private float releaseRecoverySeconds = 0.35f;
        [SerializeField, Min(0)] private float releaseExitBlendSeconds = 0.1f;
        [SerializeField, Min(0.02f)] private float lifetimeSeconds = 5;
        [SerializeField, Min(0.01f)] private float speedMetresPerSecond = 18;
        [SerializeField, Min(0.01f)] private float collisionRadius = 0.12f;
        [SerializeField, Min(0)] private float collisionSkin = 0.02f;
        [SerializeField] private WorldInfluenceProfile[] worldInfluences = Array.Empty<WorldInfluenceProfile>();
        [SerializeField] private bool suppressDefaultImpactPresentation;
        [SerializeField] private GameObject impactVisualPrefab;
        [SerializeField] private bool allowAimedCast;

        public bool AllowsAimedCast => allowAimedCast;

        public ProjectileSettings Snapshot() => Snapshot(null);

        public ProjectileSettings Snapshot(WorldInfluenceProfile[] influences)
        {
            if (visualPrefab == null) throw new InvalidOperationException("A replaceable projectile visual prefab is required.");
            foreach (var collider in visualPrefab.GetComponentsInChildren<Collider>(true))
                if (collider.enabled) throw new InvalidOperationException("Projectile visuals must not have enabled physical colliders; sweeps own collision.");
            return new ProjectileSettings(stableId, damage, manaCost, Ticks(cooldownSeconds), Ticks(releaseRecoverySeconds),
                Ticks(lifetimeSeconds), speedMetresPerSecond, collisionRadius, collisionSkin, visualPrefab, Ticks(releaseExitBlendSeconds),
                influences ?? worldInfluences, suppressDefaultImpactPresentation, impactVisualPrefab);
        }

        private static int Ticks(float seconds)
        {
            if (!float.IsFinite(seconds) || seconds < 0 || seconds > 600) throw new ArgumentOutOfRangeException(nameof(seconds));
            return Mathf.RoundToInt(seconds * SimulationClock.TicksPerSecond);
        }
    }
}
