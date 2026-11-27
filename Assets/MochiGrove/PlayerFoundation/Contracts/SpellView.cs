using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Contracts
{
    public readonly struct SpellView
    {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public Sprite Icon { get; }
        public bool Unlocked { get; }
        public float ManaCost { get; }
        public float CooldownRemaining { get; }
        public float CooldownSeconds { get; }
        public int UnlockCost { get; }
        public string PrerequisiteId { get; }

        public SpellView(string id, string name, string description, Sprite icon, bool unlocked, float manaCost, float cooldownRemaining, float cooldownSeconds, int unlockCost, string prerequisiteId = null)
        {
            Id = id;
            Name = name;
            Description = description;
            Icon = icon;
            Unlocked = unlocked;
            ManaCost = manaCost;
            CooldownRemaining = cooldownRemaining;
            CooldownSeconds = cooldownSeconds;
            UnlockCost = unlockCost;
            PrerequisiteId = prerequisiteId;
        }
    }
}
