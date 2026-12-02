using System;
using System.Collections.Generic;
using MochiGrove.Inventory;

namespace MochiGrove.PlayerFoundation.Runtime
{
    /// <summary>Adapts authored <see cref="FoundationItem"/> assets to the inventory ledger.</summary>
    public sealed class FoundationItemCatalog : IItemCatalog
    {
        private readonly Dictionary<string, ItemSpec> specs = new(StringComparer.Ordinal);

        public FoundationItemCatalog(IEnumerable<FoundationItem> items)
        {
            foreach (var item in items)
                if (item && !string.IsNullOrWhiteSpace(item.Id)) specs[item.Id] = item.Spec;
        }

        public bool TryGetSpec(string itemId, out ItemSpec spec) => specs.TryGetValue(itemId ?? "", out spec);
    }
}
