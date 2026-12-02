using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Trade;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Interaction;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.Inventory;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.PlayerUI;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost : IVendorTradeWorld
    {
        [SerializeField] private string vendorWitnessId;
        [SerializeField] private AgentVendorProfile vendorProfile;
        [SerializeField] private FoundationStack[] vendorInitialStock;
        private MissionWitnessView vendorWitness;
        private AgentId vendorId;
        private VendorTrade trade;
        private GridContainer vendorStock;
        private InputModeLease tradeInput;
        private bool TradeOpen => tradeInput != null;
        private InventoryLedger Ledger => inventory.Bag.Ledger;
        private GridContainer TradeContainer => inventory.Bag.WearingBackpack ? inventory.Bag.Backpack : inventory.Bag.Body;

        private void BindAgentTrade()
        {
            if (!vendorProfile) return;
            vendorWitness = Array.Find(witnesses, witness => witness.Identity == vendorWitnessId);
            if (!vendorWitness || appraisal == null || routines == null || !vendorProfile.PriceTable)
                throw new InvalidOperationException("Assign a civilian vendor with appraisal, routine, and prices.");
            vendorId = new AgentId(vendorWitnessId);
            if (!Ledger.TryGet(vendorProfile.StockContainerId, out vendorStock))
            {
                vendorStock = Ledger.Create(vendorProfile.StockContainerId, "vendor-stock", 4, 4,
                    ContainerLocation.HeldBy(vendorId.Value));
                var stock = new[] { vendorStock };
                foreach (var entry in vendorInitialStock)
                    if (!Ledger.TryInsert(entry.id, entry.quantity, stock))
                        throw new InvalidOperationException("The vendor's initial stock exceeds its container.");
            }
            trade = new VendorTrade(Ledger, routines, appraisal, encounterMemory, this, RestoreTrades());
            trade.BindVendor(vendorId, vendorProfile);
        }

        private void StepAgentTrade()
        {
            if (trade == null) return;
            if (TradeOpen && !CanTradeNow()) CloseAgentTrade();
        }

        internal void AddVendorInteraction(List<WorldInteraction> actions)
        {
            if (trade == null) return;
            actions.Add(new WorldInteraction("agent.trade", "interact.trade",
                () => CanTradeNow() ? vendorWitness.transform.position : null, OpenAgentTrade));
        }

        internal bool OpenAgentTrade()
        {
            if (!CanTradeNow() || !foundationUiInstance.TryGetComponent<PlayerUiView>(out var playerUi)) return false;
            tradeInput ??= modes.Acquire(InputMode.UI);
            ShowAgentTrade(playerUi);
            return true;
        }

        private void ShowAgentTrade(PlayerUiView view)
        {
            var rows = new List<PlayerTradeRow>();
            AddRows(vendorStock, TradeDirection.BuyFromVendor, "trade.buy");
            AddRows(TradeContainer, TradeDirection.SellToVendor, "trade.sell");
            view.ShowTrade(rows, CloseAgentTrade);

            void AddRows(GridContainer source, TradeDirection direction, string label)
            {
                var used = new HashSet<string>(StringComparer.Ordinal);
                foreach (var entry in source.Entries)
                {
                    if (!trade.TryQuote(new VendorTradeRequest(null, PlayerAgentId, vendorId, direction, entry.Id,
                        1, null, 0, AgentTick), out var quote, out _) || !used.Add(entry.ItemId)) continue;
                    Guid id = entry.Id;
                    string item = inventory.Items[quote.ItemId].View(1).Name;
                    string currency = inventory.Items[quote.CurrencyItemId].View(1).Name;
                    rows.Add(new PlayerTradeRow(GameStrings.Format(label, item, quote.TotalPrice, currency), () =>
                    {
                        TryAgentTrade(direction, id, quote, out _);
                        if (TradeOpen) ShowAgentTrade(view);
                    }));
                }
            }
        }

        internal bool TryAgentTrade(TradeDirection direction, Guid entry, VendorTradeQuote quote, out VendorTradeReceipt receipt)
        {
            var request = new VendorTradeRequest(Guid.NewGuid().ToString("N"), PlayerAgentId, vendorId, direction,
                entry, quote.Quantity, quote.CurrencyItemId, quote.TotalPrice, AgentTick);
            if (trade.TryTrade(request, out receipt, out var reason))
            {
                Say(GameStrings.Get("trade.success"));
                return true;
            }
            Say(GameStrings.Get(reason == "trade.exchange-rejected" ? "trade.inventory_rejected" : "trade.unavailable"));
            return false;
        }

        internal GridContainer AgentVendorStock => vendorStock;

        internal bool TryQuoteAgentTrade(TradeDirection direction, Guid entry, out VendorTradeQuote quote) =>
            trade.TryQuote(new VendorTradeRequest(null, PlayerAgentId, vendorId, direction, entry, 1, null, 0, AgentTick),
                out quote, out _);

        private bool CanTradeNow() => trade != null && routines.TryGetActivity(vendorId, out var activity) &&
            !activity.IsInterrupted && ((IVendorTradeWorld)this).CanInteract(PlayerAgentId, vendorId, AgentTick) &&
            appraisal.TryGetAttention(vendorId, PlayerAgentId, AgentTick, out var attention) &&
            attention.Attitude <= vendorProfile.MaximumAttitude;

        private void CloseAgentTrade()
        {
            if (!TradeOpen) return;
            tradeInput.Dispose();
            tradeInput = null;
            if (foundationUiInstance && foundationUiInstance.TryGetComponent<PlayerUiView>(out var uiView)) uiView.HideTrade();
        }

        bool IVendorTradeWorld.CanInteract(AgentId customer, AgentId vendor, long tick) =>
            customer.Equals(PlayerAgentId) && vendor.Equals(vendorId) && tick == AgentTick && !recovering && !Mounted &&
            panel == PlayerPanel.None && !sandbox.Orb.Active && vendorWitness.CanReactToPlayer(Session) &&
            (actor.transform.position - vendorWitness.transform.position).sqrMagnitude <= ContainerReach * ContainerReach &&
            vendorWitness.TrySeePlayer(Session, actor.transform.position + Vector3.up * .9f, out _);

        bool IVendorTradeWorld.TryGetCustomerContainer(AgentId customer, out GridContainer container)
        {
            container = customer.Equals(PlayerAgentId) ? TradeContainer : null;
            return container != null;
        }

        bool IVendorTradeWorld.TryDescribeEncounter(in VendorTradeRequest request, out AgentEncounter encounter)
        {
            long tick = request.Tick;
            encounter = new AgentEncounter(request.TradeId, vendorId, default, AgentPoint(actor.transform.position),
                tick, tick + 18000, 1, TravellerDescription);
            return true;
        }

        bool IVendorTradeWorld.TryExchange(in VendorTradeRequest request, in VendorTradeQuote quote, GridContainer stock,
            GridContainer customer)
        {
            bool buy = request.Direction == TradeDirection.BuyFromVendor;
            return Ledger.TryExchangeExact(Ledger.Find(request.SourceEntryId), request.Quantity, buy ? stock : customer,
                buy ? customer : stock, quote.CurrencyItemId, quote.TotalPrice);
        }

    }
}
