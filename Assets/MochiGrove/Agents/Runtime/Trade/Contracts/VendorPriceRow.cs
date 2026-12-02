using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.Trade
{
    [Serializable]
    public struct VendorPriceRow
    {
        [SerializeField] private string itemId;
        [SerializeField] private TradeDirection direction;
        [SerializeField, Min(1)] private int unitPrice;

        public string ItemId => itemId;
        public TradeDirection Direction => direction;
        public int UnitPrice => unitPrice;
    }
}
