using MochiGrove.Gameplay.Runtime.Abilities;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Player Foundation/Spell")]
    public sealed class FoundationSpell : ScriptableObject
    {
        [SerializeField] private string id, displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField] private Sprite icon;
        [SerializeField] private ProjectileAbilityDefinition ability;
        [SerializeField] private bool utility;
        [SerializeField, Min(0)] private float utilityMana, utilityCooldownSeconds;
        [SerializeField, Min(0)] private int unlockCost;
        [SerializeField] private string prerequisiteId;
        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public ProjectileAbilityDefinition Ability => ability;
        public bool IsUtility => utility;
        public float UtilityMana => utilityMana;
        public float UtilityCooldownSeconds => utilityCooldownSeconds;
        public int UnlockCost => unlockCost;
        public string PrerequisiteId => prerequisiteId;
    }
}
