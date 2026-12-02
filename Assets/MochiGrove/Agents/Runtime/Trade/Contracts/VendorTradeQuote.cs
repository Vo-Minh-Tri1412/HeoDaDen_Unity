namespace MochiGrove.Agents.Runtime.Trade
{
    public readonly struct VendorTradeQuote
    {
        public string ItemId { get; }
        public int Quantity { get; }
        public string CurrencyItemId { get; }
        public int TotalPrice { get; }

        public VendorTradeQuote(string itemId, int quantity, string currencyItemId, int totalPrice)
        {
            ItemId = itemId;
            Quantity = quantity;
            CurrencyItemId = currencyItemId;
            TotalPrice = totalPrice;
        }
    }
}
