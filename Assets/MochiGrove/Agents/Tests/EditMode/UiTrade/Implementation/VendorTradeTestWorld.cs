using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Trade;
using MochiGrove.Inventory;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.UiTrade
{
    internal sealed class VendorTradeTestWorld : IVendorTradeWorld, IItemCatalog, IAgentRoutine, IAgentAttention, IEncounterMemory
    {
        internal static readonly AgentId Buyer = new("buyer");
        internal static readonly AgentId Vendor = new("vendor");
        internal const string ActivityId = "test.trade";
        internal const string StockId = "test.stock";
        internal const string PackId = "test.pack";
        internal const string Goods = "test.goods";
        internal const string Currency = "test.currency";
        internal const string Filler = "test.filler";
        internal const long Tick = 20;
        private static readonly AgentWorldPoint Location = new("test.region", Vector3.one);

        internal readonly InventoryLedger Ledger;
        internal readonly GridContainer Stock;
        internal readonly GridContainer Pack;
        internal readonly List<AgentEncounter> RecordedEncounters = new();
        internal readonly string[] Description = { "test.appearance" };
        internal InventoryLedger CommittedLedger { get; private set; }
        internal int ExchangeAttempts { get; private set; }
        internal bool IsOpen = true;
        internal bool IsInterrupted;
        internal bool AllowsAccess = true;
        internal bool GoodsInCatalog = true;
        internal bool HasAttention = true;
        internal bool HasDescription = true;
        internal AgentAttitude Attitude = AgentAttitude.Attentive;
        internal GridContainer AccessiblePack;
        internal Action DuringExchange;

        internal VendorTradeTestWorld()
        {
            Ledger = new InventoryLedger(this);
            Stock = Ledger.Create(StockId, "test.stock-kind", 3, 1, ContainerLocation.HeldBy(Vendor.Value));
            Pack = Ledger.Create(PackId, InventoryKinds.Backpack, 3, 1, ContainerLocation.HeldBy(Buyer.Value));
            AccessiblePack = Pack;
        }

        public bool CanInteract(AgentId customer, AgentId vendor, long tick) =>
            AllowsAccess && customer.Equals(Buyer) && vendor.Equals(Vendor);

        public bool TryGetCustomerContainer(AgentId customer, out GridContainer container)
        {
            container = AccessiblePack;
            return customer.Equals(Buyer) && container != null;
        }

        public bool TryDescribeEncounter(in VendorTradeRequest request, out AgentEncounter encounter)
        {
            encounter = new AgentEncounter("test.world-description", Vendor, default, Location, request.Tick,
                request.Tick + 100, 0.85f, Description);
            return HasDescription;
        }

        public bool TryExchange(in VendorTradeRequest request, in VendorTradeQuote quote, GridContainer stock,
            GridContainer customer)
        {
            ExchangeAttempts++;
            Assert.That(stock, Is.SameAs(Stock));
            Assert.That(customer, Is.SameAs(Pack));
            DuringExchange?.Invoke();

            // Model the atomic port with a detached ledger. A failed staged write never reaches either live container.
            var candidate = InventoryLedger.Restore(this, (CommittedLedger ?? Ledger).Capture(), out var restore);
            Assert.That(restore.Clean, Is.True);
            var entry = candidate.Find(request.SourceEntryId);
            bool buying = request.Direction == TradeDirection.BuyFromVendor;
            var source = candidate.Get(buying ? StockId : PackId);
            var payer = candidate.Get(buying ? PackId : StockId);
            if (entry?.Container != source || entry.ItemId != quote.ItemId ||
                !candidate.TryConsume(quote.CurrencyItemId, quote.TotalPrice, new[] { payer }) ||
                !candidate.TryMoveAuto(entry, request.Quantity, new[] { payer }) ||
                !candidate.TryInsert(quote.CurrencyItemId, quote.TotalPrice, new[] { source }))
                return false;

            CommittedLedger = candidate;
            return true;
        }

        public bool TryGetSpec(string itemId, out ItemSpec spec)
        {
            if ((itemId == Goods && GoodsInCatalog) || itemId == Currency || itemId == Filler)
            {
                spec = new ItemSpec(itemId, 1, 1, itemId == Filler ? 1 : 20, 0);
                return true;
            }
            spec = default;
            return false;
        }

        public bool TryGetActivity(AgentId actor, out RoutineActivity activity)
        {
            activity = new RoutineActivity("test.routine", "test.block", IsOpen ? ActivityId : "test.closed",
                0, 0, IsInterrupted);
            return actor.Equals(Vendor);
        }

        public bool TryGetAttention(AgentId observer, AgentId actor, long tick, out AgentAttention attention)
        {
            attention = new AgentAttention(Vendor, Buyer, Location, Attitude, 1, Tick, Tick + 5);
            return HasAttention && observer.Equals(Vendor) && actor.Equals(Buyer);
        }

        public bool RecordFirsthand(in AgentEncounter encounter)
        {
            RecordedEncounters.Add(encounter);
            return true;
        }

        public event Action<RoutineCheckIn> CheckInOpened { add { } remove { } }
        public event Action<RoutineCheckIn> CheckInMissed { add { } remove { } }
        public event Action<LearnedRoutine> RoutineLearned { add { } remove { } }
        public void Step(AgentId actor, in RoutineTime time) => throw new NotSupportedException();
        public bool TryInterrupt(AgentId actor, string interruptionId) => throw new NotSupportedException();
        public bool TryResume(AgentId actor, string interruptionId) => throw new NotSupportedException();
        public bool AcknowledgeCheckIn(string checkInId, in ReportReceipt receipt) => throw new NotSupportedException();
        public bool RecordLearning(in LearnedRoutine learning) => throw new NotSupportedException();
        public void CollectObservers(AgentId actor, long tick, List<AgentAttention> destination) => throw new NotSupportedException();
        public bool AcceptReport(in ReportReceipt receipt) => throw new NotSupportedException();
        public void Collect(AgentId observer, long tick, List<AgentEncounter> destination) => throw new NotSupportedException();
    }
}
