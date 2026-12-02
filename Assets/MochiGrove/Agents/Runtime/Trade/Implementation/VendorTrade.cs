using System;
using System.Collections.Generic;
using MochiGrove.Inventory;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.Trade
{
    /// <summary>Session service. The host orders trade requests with the other simulation writes.</summary>
    public sealed class VendorTrade : IVendorTrade
    {
        private readonly InventoryLedger ledger;
        private readonly IAgentRoutine routines;
        private readonly IAgentAttention attention;
        private readonly IEncounterMemory memory;
        private readonly IVendorTradeWorld world;
        private readonly Dictionary<AgentId, AgentVendorProfile> vendors = new();
        private readonly Dictionary<string, VendorTradeReceipt> completed = new(StringComparer.Ordinal);
        private bool committing;

        public event Action<VendorTradeReceipt> Traded;

        public VendorTrade(InventoryLedger ledger, IAgentRoutine routines, IAgentAttention attention,
            IEncounterMemory memory, IVendorTradeWorld world, IEnumerable<VendorTradeReceipt> completedTrades = null)
        {
            this.ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            this.routines = routines ?? throw new ArgumentNullException(nameof(routines));
            this.attention = attention ?? throw new ArgumentNullException(nameof(attention));
            this.memory = memory ?? throw new ArgumentNullException(nameof(memory));
            this.world = world ?? throw new ArgumentNullException(nameof(world));

            if (completedTrades == null) return;
            foreach (var receipt in completedTrades)
            {
                var request = receipt.Request;
                var quote = receipt.Quote;
                if (!IsId(request.TradeId) || !IsValidRequest(request) ||
                    string.IsNullOrWhiteSpace(quote.ItemId) || quote.Quantity != request.Quantity ||
                    string.IsNullOrWhiteSpace(quote.CurrencyItemId) || quote.TotalPrice <= 0 ||
                    !MatchesQuotedPrice(request, quote) ||
                    !TrySnapshotEncounter(request, receipt.VendorEncounter, out var encounter) ||
                    !completed.TryAdd(request.TradeId, new VendorTradeReceipt(request, quote, encounter)))
                    throw new ArgumentException("Invalid or duplicate completed trade.", nameof(completedTrades));
            }
        }

        public void BindVendor(AgentId vendor, AgentVendorProfile profile)
        {
            if (!vendor.IsValid) throw new ArgumentException("Expected a stable vendor ID.", nameof(vendor));
            if (!profile) throw new ArgumentNullException(nameof(profile));
            vendors[vendor] = profile;
        }

        public void UnbindVendor(AgentId vendor) => vendors.Remove(vendor);

        /// <summary>Returns detached session facts for the host's inventory checkpoint.</summary>
        public VendorTradeReceipt[] CaptureCompletedTrades()
        {
            var receipts = new VendorTradeReceipt[completed.Count];
            completed.Values.CopyTo(receipts, 0);
            Array.Sort(receipts, (a, b) => string.CompareOrdinal(a.Request.TradeId, b.Request.TradeId));
            return receipts;
        }

        public bool TryQuote(in VendorTradeRequest request, out VendorTradeQuote quote, out string reasonId) =>
            TryReadQuote(request, out quote, out _, out _, out reasonId);

        public bool TryTrade(in VendorTradeRequest request, out VendorTradeReceipt receipt, out string reasonId)
        {
            receipt = default;
            if (!IsId(request.TradeId) || !IsValidRequest(request))
                return Reject("trade.invalid-request", out reasonId);
            if (completed.TryGetValue(request.TradeId, out var existing))
            {
                if (!MatchesCompletedRequest(request, existing))
                    return Reject("trade.id-conflict", out reasonId);
                receipt = existing;
                reasonId = null;
                return true;
            }
            if (committing) return Reject("trade.in-progress", out reasonId);

            committing = true;
            try
            {
                if (!TryReadQuote(request, out var quote, out var stock, out var customer, out reasonId))
                    return false;
                if (!MatchesQuotedPrice(request, quote))
                    return Reject("trade.quote-changed", out reasonId);
                if (!world.TryDescribeEncounter(request, out var perceived) ||
                    !TrySnapshotEncounter(request, perceived, out var encounter))
                    return Reject("trade.no-encounter", out reasonId);
                if (!world.TryExchange(request, quote, stock, customer))
                    return Reject("trade.exchange-rejected", out reasonId);

                receipt = new VendorTradeReceipt(request, quote, encounter);
                completed.Add(request.TradeId, receipt);
                // The exchange is already final even if the memory owner reports a duplicate or rejects the fact.
                if (!memory.RecordFirsthand(encounter))
                    Debug.LogWarning($"Vendor trade '{request.TradeId}' committed, but encounter '{encounter.EncounterId}' was not accepted.");
            }
            finally
            {
                committing = false;
            }
            Traded?.Invoke(receipt);
            return true;
        }

        private bool TryReadQuote(in VendorTradeRequest request, out VendorTradeQuote quote, out GridContainer stock,
            out GridContainer customer, out string reasonId)
        {
            quote = default;
            stock = customer = null;
            if (!IsValidRequest(request))
                return Reject("trade.invalid-request", out reasonId);
            if (!vendors.TryGetValue(request.Vendor, out var profile) || !profile)
                return Reject("trade.no-vendor", out reasonId);
            if (!routines.TryGetActivity(request.Vendor, out var activity) || activity.IsInterrupted ||
                activity.StartedTick > request.Tick || !IsTradingActivity(profile.TradingActivityIds, activity.ActivityId))
                return Reject("trade.closed", out reasonId);
            if (!world.CanInteract(request.Customer, request.Vendor, request.Tick) ||
                !world.TryGetCustomerContainer(request.Customer, out customer) || !ledger.Owns(customer))
                return Reject("trade.no-access", out reasonId);
            if (!attention.TryGetAttention(request.Vendor, request.Customer, request.Tick, out var current) ||
                !current.Observer.Equals(request.Vendor) || !current.ObservedActor.Equals(request.Customer) ||
                current.SampleTick > request.Tick || request.Tick >= current.ExpiresTick ||
                current.Attitude < AgentAttitude.Normal || current.Attitude > AgentAttitude.Hostile ||
                profile.MaximumAttitude < AgentAttitude.Normal || profile.MaximumAttitude > AgentAttitude.Hostile ||
                current.Attitude > profile.MaximumAttitude)
                return Reject("trade.attitude", out reasonId);
            if (!ledger.TryGet(profile.StockContainerId, out stock) || stock == customer)
                return Reject("trade.no-stock-container", out reasonId);

            var source = request.Direction == TradeDirection.BuyFromVendor ? stock : customer;
            var entry = ledger.Find(request.SourceEntryId);
            if (entry?.Container != source || request.Quantity > entry.Quantity ||
                (!entry.Stackable && request.Quantity != entry.Quantity))
                return Reject("trade.entry-unavailable", out reasonId);

            var prices = profile.PriceTable;
            if (!prices || !IsId(prices.CurrencyItemId) ||
                !ledger.Catalog.TryGetSpec(prices.CurrencyItemId, out _))
                return Reject("trade.bad-currency", out reasonId);
            if (!ledger.Catalog.TryGetSpec(entry.ItemId, out _))
                return Reject("trade.unknown-item", out reasonId);
            int price = UnitPrice(prices.Prices, entry.ItemId, request.Direction);
            if (price <= 0 || price > int.MaxValue / request.Quantity)
                return Reject("trade.bad-price", out reasonId);

            quote = new VendorTradeQuote(entry.ItemId, request.Quantity, prices.CurrencyItemId, price * request.Quantity);
            reasonId = null;
            return true;
        }

        private static bool IsValidRequest(in VendorTradeRequest request) =>
            request.Customer.IsValid && request.Vendor.IsValid && !request.Customer.Equals(request.Vendor) &&
            (request.Direction == TradeDirection.BuyFromVendor || request.Direction == TradeDirection.SellToVendor) &&
            request.SourceEntryId != Guid.Empty && request.Quantity > 0 && request.Tick >= 0;

        private static bool MatchesQuotedPrice(in VendorTradeRequest request, in VendorTradeQuote quote) =>
            request.QuotedCurrencyItemId == quote.CurrencyItemId && request.QuotedTotalPrice == quote.TotalPrice;

        private static bool MatchesCompletedRequest(in VendorTradeRequest request, in VendorTradeReceipt receipt)
        {
            var previous = receipt.Request;
            return request.Customer.Equals(previous.Customer) && request.Vendor.Equals(previous.Vendor) &&
                request.Direction == previous.Direction && request.SourceEntryId == previous.SourceEntryId &&
                request.Quantity == previous.Quantity && MatchesQuotedPrice(request, receipt.Quote);
        }

        private static bool IsTradingActivity(IReadOnlyList<string> authored, string current)
        {
            if (string.IsNullOrWhiteSpace(current) || authored == null) return false;
            for (int i = 0; i < authored.Count; i++)
                if (authored[i] == current) return true;
            return false;
        }

        private static int UnitPrice(IReadOnlyList<VendorPriceRow> prices, string itemId, TradeDirection direction)
        {
            int price = 0;
            for (int i = 0; prices != null && i < prices.Count; i++)
            {
                var row = prices[i];
                if (row.ItemId != itemId || row.Direction != direction) continue;
                if (price != 0 || row.UnitPrice <= 0) return 0;
                price = row.UnitPrice;
            }
            return price;
        }

        private static bool TrySnapshotEncounter(in VendorTradeRequest request, in AgentEncounter perceived,
            out AgentEncounter encounter)
        {
            encounter = default;
            var position = perceived.Location.Position;
            var tags = perceived.DescriptionTags;
            if (!perceived.Observer.Equals(request.Vendor) ||
                (perceived.RecognizedTarget.IsValid && !perceived.RecognizedTarget.Equals(request.Customer)) ||
                perceived.ObservedTick != request.Tick || perceived.ExpiresTick <= perceived.ObservedTick ||
                !float.IsFinite(perceived.Confidence01) || perceived.Confidence01 < 0f || perceived.Confidence01 > 1f ||
                !IsId(perceived.Location.RegionId) ||
                !float.IsFinite(position.x) || !float.IsFinite(position.y) || !float.IsFinite(position.z) ||
                tags == null || tags.Count == 0)
                return false;

            var snapshot = new string[tags.Count];
            for (int i = 0; i < snapshot.Length; i++)
            {
                if (!IsId(tags[i])) return false;
                snapshot[i] = tags[i];
            }
            encounter = new AgentEncounter("vendor-trade:" + request.TradeId, perceived.Observer,
                perceived.RecognizedTarget, perceived.Location, perceived.ObservedTick, perceived.ExpiresTick,
                perceived.Confidence01, Array.AsReadOnly(snapshot));
            return true;
        }

        private static bool IsId(string value) => !string.IsNullOrWhiteSpace(value) && value == value.Trim();

        private static bool Reject(string reason, out string reasonId)
        {
            reasonId = reason;
            return false;
        }
    }
}
