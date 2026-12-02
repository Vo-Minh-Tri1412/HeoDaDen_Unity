using System;

namespace MochiGrove.Agents.Runtime.Trade
{
    public readonly struct VendorTradeRequest
    {
        public string TradeId { get; }
        public AgentId Customer { get; }
        public AgentId Vendor { get; }
        public TradeDirection Direction { get; }
        public Guid SourceEntryId { get; }
        public int Quantity { get; }
        public string QuotedCurrencyItemId { get; }
        public int QuotedTotalPrice { get; }
        public long Tick { get; }

        public VendorTradeRequest(string tradeId, AgentId customer, AgentId vendor, TradeDirection direction,
            Guid sourceEntryId, int quantity, string quotedCurrencyItemId, int quotedTotalPrice, long tick)
        {
            TradeId = tradeId;
            Customer = customer;
            Vendor = vendor;
            Direction = direction;
            SourceEntryId = sourceEntryId;
            Quantity = quantity;
            QuotedCurrencyItemId = quotedCurrencyItemId;
            QuotedTotalPrice = quotedTotalPrice;
            Tick = tick;
        }
    }
}
