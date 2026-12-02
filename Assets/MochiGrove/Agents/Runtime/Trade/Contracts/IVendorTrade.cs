using System;

namespace MochiGrove.Agents.Runtime.Trade
{
    public interface IVendorTrade
    {
        event Action<VendorTradeReceipt> Traded;
        bool TryQuote(in VendorTradeRequest request, out VendorTradeQuote quote, out string reasonId);
        bool TryTrade(in VendorTradeRequest request, out VendorTradeReceipt receipt, out string reasonId);
    }
}
