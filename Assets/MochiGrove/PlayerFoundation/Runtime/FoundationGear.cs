using System;
using MochiGrove.PlayerFoundation.Contracts;

namespace MochiGrove.PlayerFoundation.Runtime
{
    [Serializable]
    public struct FoundationGear
    {
        public EquipmentSlot slot;
        public string id;
        public FoundationGear(EquipmentSlot slot, string id) { this.slot = slot; this.id = id; }
    }
}
