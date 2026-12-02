namespace MochiGrove.Agents.Runtime.Trade
{
    public readonly struct VendorTradeReceipt
    {
        public VendorTradeRequest Request { get; }
        public VendorTradeQuote Quote { get; }
        public AgentEncounter VendorEncounter { get; }

        public VendorTradeReceipt(VendorTradeRequest request, VendorTradeQuote quote, AgentEncounter vendorEncounter)
        {
            Request = request;
            Quote = quote;
            VendorEncounter = vendorEncounter;
        }
    }
}
