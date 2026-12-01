using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Abilities
{
    public readonly struct ProjectileSettings
    {
        private readonly IReadOnlyList<WorldInfluenceProfile> worldInfluences;
        public string Id { get; }
        public float Damage { get; }
        public float ManaCost { get; }
        public int CooldownTicks { get; }
        public int RecoveryTicks { get; }
        public int ExitBlendTicks { get; }
        public int LifetimeTicks { get; }
        public float Speed { get; }
        public float Radius { get; }
        public float Skin { get; }
        public GameObject VisualPrefab { get; }
        public IReadOnlyList<WorldInfluenceProfile> WorldInfluences => worldInfluences ?? Array.Empty<WorldInfluenceProfile>();
        public bool SuppressDefaultImpactPresentation { get; }
        public GameObject ImpactVisualPrefab { get; }

        public ProjectileSettings(string id, float damage, float manaCost, int cooldownTicks, int recoveryTicks,
            int lifetimeTicks, float speed, float radius, float skin, GameObject visualPrefab = null, int exitBlendTicks = 0,
            WorldInfluenceProfile[] influences = null, bool suppressDefaultImpactPresentation = false, GameObject impactVisualPrefab = null)
        {
            if (string.IsNullOrWhiteSpace(id) || !float.IsFinite(damage) || damage < 0 || !float.IsFinite(manaCost) ||
                manaCost < 0 || cooldownTicks < 0 || recoveryTicks < 1 || exitBlendTicks < 0 || exitBlendTicks >= recoveryTicks || lifetimeTicks < 1 ||
                !float.IsFinite(speed) || speed <= 0 || !float.IsFinite(radius) || radius <= 0 || !float.IsFinite(skin) || skin < 0)
                throw new ArgumentException("Invalid projectile ability configuration.");
            Id = id; Damage = damage; ManaCost = manaCost; CooldownTicks = cooldownTicks;
            RecoveryTicks = recoveryTicks; ExitBlendTicks = exitBlendTicks; LifetimeTicks = lifetimeTicks;
            Speed = speed; Radius = radius; Skin = skin; VisualPrefab = visualPrefab;
            SuppressDefaultImpactPresentation = suppressDefaultImpactPresentation;
            ImpactVisualPrefab = impactVisualPrefab;
            worldInfluences = null;
            if (influences is { Length: > 0 })
            {
                var copy = (WorldInfluenceProfile[])influences.Clone();
                for (int i = 0; i < copy.Length; i++)
                    if (copy[i] == null || Array.IndexOf(copy, copy[i]) != i)
                        throw new ArgumentException("Projectile world influences must be assigned and unique.");
                worldInfluences = Array.AsReadOnly(copy);
            }
        }
    }
}
