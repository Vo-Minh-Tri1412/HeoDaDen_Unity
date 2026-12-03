using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.PlayerFoundation.Runtime.Burst;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    /// <summary>
    /// An element is a set of properties (its world influences) plus a visual carrier. Every element can be cast
    /// through every <see cref="CastMethod"/>; what happens is decided by the influences meeting the world.
    /// Special skills for one element x method pair are data overrides, optionally gated by a progress flag.
    /// </summary>
    [CreateAssetMenu(menuName = "MochiGrove/Magic/Element")]
    public sealed class MagicElement : ScriptableObject
    {
        [Serializable]
        public struct MethodOverride
        {
            public CastMethod method;
            public FoundationSpell spell;
            public BurstOutcomeProfile burst;
            [Tooltip("Require this Burst override before using the element with this method.")]
            public bool requireBurstOverride;
            [Tooltip("Optional progress flag that must be set for the override to apply.")]
            public string requiredFlag;
        }

        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;
        [Tooltip("Carrier for drawn/aimed deliveries: visuals, speed, radius. Must be unlocked to cast the element.")]
        [SerializeField] private FoundationSpell drawing;
        [Tooltip("Legacy alternate action. Prefer a Placed override.")]
        [SerializeField] private FoundationSpell alternate;
        [SerializeField] private WorldInfluenceProfile[] influences = Array.Empty<WorldInfluenceProfile>();
        [Tooltip("Pure mana never turns into matter (light, darkness): no collision, no impact, no contact damage, no push.")]
        [SerializeField] private bool pureMana;
        [Tooltip("World trace kinds emitted where this element is cast (e.g. Light, Darkness, Smoke). Read by perception.")]
        [SerializeField] private string[] traces = Array.Empty<string>();
        [SerializeField, Min(1)] private float traceRange = 18;
        [SerializeField] private MethodOverride[] overrides = Array.Empty<MethodOverride>();

        public string Id => id;
        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public FoundationSpell Drawing => drawing;
        public FoundationSpell Alternate => alternate;
        public bool PureMana => pureMana;
        public IReadOnlyList<WorldInfluenceProfile> Influences => influences;
        public IReadOnlyList<string> Traces => traces;
        public float TraceRange => traceRange;
        public IReadOnlyList<MethodOverride> Overrides => overrides;

        public ProjectileSettings CreateDrawing() => drawing.Ability.Snapshot(influences);
    }
}
