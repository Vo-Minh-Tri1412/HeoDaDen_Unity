using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Contracts
{
    public readonly struct EquipmentView
    {
        public EquipmentSlot Slot { get; }
        public ItemView Item { get; }

        public EquipmentView(EquipmentSlot slot, ItemView item)
        {
            Slot = slot;
            Item = item;
        }
    }
}
