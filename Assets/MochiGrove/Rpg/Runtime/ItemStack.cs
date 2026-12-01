using System;
using UnityEngine;

namespace MochiGrove.Rpg.Runtime
{
    [Serializable]
    public struct ItemStack
    {
        [SerializeField] private string itemId;
        [SerializeField] private int quantity;
        public string ItemId => itemId;
        public int Quantity => quantity;

        public ItemStack(string itemId, int quantity)
        { this.itemId = itemId; this.quantity = quantity; }
    }
}
