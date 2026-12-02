using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.Trade
{
    [CreateAssetMenu(menuName = "MochiGrove/Agents/Vendor Price Table")]
    public sealed class VendorPriceTable : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string currencyItemId;
        [SerializeField] private VendorPriceRow[] prices = Array.Empty<VendorPriceRow>();

        public string Id => id;
        public string CurrencyItemId => currencyItemId;
        public IReadOnlyList<VendorPriceRow> Prices => prices;
    }
}
