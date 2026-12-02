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
        /// <summary>Extra mana per metre of committed path (stroke length cost).</summary>
        public float ManaPerMetre { get; }
        /// <summary>Pure-mana deliveries (light, darkness) never collide, stop or deal contact damage.</summary>
        public bool PassesThrough { get; }

        public ProjectileSettings(string id, float damage, float manaCost, int cooldownTicks, int recoveryTicks,
            int lifetimeTicks, float speed, float radius, float skin, GameObject visualPrefab = null, int exitBlendTicks = 0,
            WorldInfluenceProfile[] influences = null, bool suppressDefaultImpactPresentation = false, GameObject impactVisualPrefab = null,
            float manaPerMetre = 0, bool passesThrough = false)
        {
            if (string.IsNullOrWhiteSpace(id) || !float.IsFinite(damage) || damage < 0 || !float.IsFinite(manaCost) ||
                manaCost < 0 || cooldownTicks < 0 || recoveryTicks < 1 || exitBlendTicks < 0 || exitBlendTicks >= recoveryTicks || lifetimeTicks < 1 ||
                !float.IsFinite(speed) || speed <= 0 || !float.IsFinite(radius) || radius <= 0 || !float.IsFinite(skin) || skin < 0 ||
                !float.IsFinite(manaPerMetre) || manaPerMetre < 0 || passesThrough && damage > 0)
                throw new ArgumentException("Invalid projectile ability configuration.");
            Id = id; Damage = damage; ManaCost = manaCost; CooldownTicks = cooldownTicks;
            RecoveryTicks = recoveryTicks; ExitBlendTicks = exitBlendTicks; LifetimeTicks = lifetimeTicks;
            Speed = speed; Radius = radius; Skin = skin; VisualPrefab = visualPrefab;
            SuppressDefaultImpactPresentation = suppressDefaultImpactPresentation;
            ImpactVisualPrefab = impactVisualPrefab;
            ManaPerMetre = manaPerMetre; PassesThrough = passesThrough;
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

        /// <summary>Same carrier with a different identity, cost and cooldown (used to compose element x cast-method skills).</summary>
        public ProjectileSettings With(string id, float manaCost, float manaPerMetre, int cooldownTicks, bool passesThrough)
        {
            var copy = new WorldInfluenceProfile[WorldInfluences.Count];
            for (int i = 0; i < copy.Length; i++) copy[i] = WorldInfluences[i];
            return new ProjectileSettings(id, passesThrough ? 0 : Damage, manaCost, cooldownTicks, RecoveryTicks, LifetimeTicks, Speed,
                Radius, Skin, VisualPrefab, ExitBlendTicks, copy, SuppressDefaultImpactPresentation || passesThrough,
                passesThrough ? null : ImpactVisualPrefab, manaPerMetre, passesThrough);
        }

        public float CostFor(float pathLength) => ManaCost + ManaPerMetre * Mathf.Max(0, pathLength);
    }
}
