using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Contracts
{
    public readonly struct HotbarView
    {
        public int Slot { get; }
        public HotbarKind Kind { get; }
        public string Id { get; }
        public string Name { get; }
        public Sprite Icon { get; }
        public int Quantity { get; }
        public float CooldownRemaining { get; }
        public float CooldownSeconds { get; }

        public HotbarView(int slot, HotbarKind kind, string id, string name, Sprite icon, int quantity, float cooldownRemaining, float cooldownSeconds = 0)
        {
            Slot = slot;
            Kind = kind;
            Id = id;
            Name = name;
            Icon = icon;
            Quantity = quantity;
            CooldownRemaining = cooldownRemaining;
            CooldownSeconds = cooldownSeconds;
        }
    }
}
