using MochiGrove.Inventory;

namespace MochiGrove.Agents.Runtime.Trade
{
    public interface IVendorTradeWorld
    {
        bool CanInteract(AgentId customer, AgentId vendor, long tick);
        bool TryGetCustomerContainer(AgentId customer, out GridContainer container);
        bool TryDescribeEncounter(in VendorTradeRequest request, out AgentEncounter encounter);

        // Commit the exact entry and payment together through InventoryLedger. False leaves both containers unchanged.
        bool TryExchange(in VendorTradeRequest request, in VendorTradeQuote quote, GridContainer stock,
            GridContainer customer);
    }
}
