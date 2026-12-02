using System;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Trade;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class AgentTradeSave
    {
        public string id, customer, vendor, entry, itemId, currencyId;
        public TradeDirection direction;
        public int quantity, price;
        public long tick;
        public AgentEncounterSave encounter;

        internal AgentTradeSave(in VendorTradeReceipt receipt)
        {
            var request = receipt.Request;
            id = request.TradeId;
            customer = request.Customer.Value;
            vendor = request.Vendor.Value;
            entry = request.SourceEntryId.ToString("N");
            itemId = receipt.Quote.ItemId;
            currencyId = receipt.Quote.CurrencyItemId;
            direction = request.Direction;
            quantity = request.Quantity;
            price = receipt.Quote.TotalPrice;
            tick = request.Tick;
            encounter = new AgentEncounterSave(receipt.VendorEncounter);
        }

        internal VendorTradeReceipt ToReceipt() => new(
            new VendorTradeRequest(id, new AgentId(customer), new AgentId(vendor), direction, Guid.ParseExact(entry, "N"),
                quantity, currencyId, price, tick),
            new VendorTradeQuote(itemId, quantity, currencyId, price),
            encounter.ToEncounter());
    }
}
