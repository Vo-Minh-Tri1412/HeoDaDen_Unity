using System;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Magic/Element")]
    public sealed class MagicElement : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;
        [SerializeField] private FoundationSpell drawing;
        [SerializeField] private FoundationSpell alternate;
        [SerializeField] private WorldInfluenceProfile[] influences = Array.Empty<WorldInfluenceProfile>();

        public string Id => id;
        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public FoundationSpell Drawing => drawing;
        public FoundationSpell Alternate => alternate;

        public ProjectileSettings CreateDrawing() => drawing.Ability.Snapshot(influences);
    }
}
