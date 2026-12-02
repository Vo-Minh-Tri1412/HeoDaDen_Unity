using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.Trade
{
    [CreateAssetMenu(menuName = "MochiGrove/Agents/Vendor Profile")]
    public sealed class AgentVendorProfile : ScriptableObject
    {
        [SerializeField] private string stockContainerId;
        [SerializeField] private VendorPriceTable priceTable;
        [SerializeField] private string[] tradingActivityIds = Array.Empty<string>();
        [Tooltip("Trading is offered only while the vendor's attitude toward the buyer is at or below this step (calmer).")]
        [SerializeField] private AgentAttitude maximumAttitude = AgentAttitude.Attentive;

        public string StockContainerId => stockContainerId;
        public VendorPriceTable PriceTable => priceTable;
        public IReadOnlyList<string> TradingActivityIds => tradingActivityIds;
        public AgentAttitude MaximumAttitude => maximumAttitude;
    }
}
