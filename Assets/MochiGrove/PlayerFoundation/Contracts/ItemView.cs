using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Contracts
{
    public readonly struct ItemView
    {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public Sprite Icon { get; }
        public int Quantity { get; }
        public ItemKind Kind { get; }
        public EquipmentSlot Slot { get; }
        public PlayerStats Modifiers { get; }

        public ItemView(string id, string name, string description, Sprite icon, int quantity, ItemKind kind, EquipmentSlot slot, PlayerStats modifiers)
        {
            Id = id;
            Name = name;
            Description = description;
            Icon = icon;
            Quantity = quantity;
            Kind = kind;
            Slot = slot;
            Modifiers = modifiers;
        }
    }
}
