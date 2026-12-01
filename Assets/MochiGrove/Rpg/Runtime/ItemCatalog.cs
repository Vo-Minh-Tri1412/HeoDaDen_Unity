using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Rpg.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/RPG/Item Catalog")]
    public sealed class ItemCatalog : ScriptableObject
    {
        [SerializeField] private ItemDefinition[] items;

        public IReadOnlyDictionary<string, ItemDefinition> BuildIndex()
        {
            var index = new Dictionary<string, ItemDefinition>(StringComparer.Ordinal);
            if (items == null || items.Length == 0)
                throw new InvalidOperationException("Item catalog is empty.");
            foreach (var item in items)
            {
                if (!item || string.IsNullOrWhiteSpace(item.Id) || item.Id.Trim() != item.Id ||
                    string.IsNullOrWhiteSpace(item.DisplayName) || item.StackLimit < 1)
                    throw new InvalidOperationException("Invalid item definition in catalog.");
                if (!index.TryAdd(item.Id, item))
                    throw new InvalidOperationException("Duplicate item ID: " + item.Id);
            }
            return index;
        }
    }
}
