using System;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Trade;
using MochiGrove.Inventory;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static MochiGrove.Agents.Tests.EditMode.UiTrade.VendorTradeTestWorld;
using Object = UnityEngine.Object;

namespace MochiGrove.Agents.Tests.EditMode.UiTrade
{
    public sealed class VendorTradeTests
    {
        private VendorTradeTestWorld world;
        private AgentVendorProfile profile;
        private VendorPriceTable table;
        private VendorTrade trade;

        [SetUp]
        public void SetUp()
        {
            world = new VendorTradeTestWorld();
            table = ScriptableObject.CreateInstance<VendorPriceTable>();
            SetPrices(Currency, 7, 4);
            profile = ScriptableObject.CreateInstance<AgentVendorProfile>();
            var asset = new SerializedObject(profile);
            asset.FindProperty("stockContainerId").stringValue = StockId;
            asset.FindProperty("priceTable").objectReferenceValue = table;
            var activities = asset.FindProperty("tradingActivityIds");
            activities.arraySize = 1;
            activities.GetArrayElementAtIndex(0).stringValue = ActivityId;
            asset.ApplyModifiedPropertiesWithoutUndo();
            trade = CreateTrade();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(profile);
            Object.DestroyImmediate(table);
        }

        [TestCase(TradeDirection.BuyFromVendor, 7)]
        [TestCase(TradeDirection.SellToVendor, 4)]
        public void TradeExchangesExactStatefulEntryAndCurrency(TradeDirection direction, int price)
        {
            var source = direction == TradeDirection.BuyFromVendor ? world.Stock : world.Pack;
            var payer = source == world.Stock ? world.Pack : world.Stock;
            var entry = Insert(source, Goods, 1, "test.state");
            Insert(source, Goods, 1, "test.other-state");
            Insert(payer, Currency, 10);
            var draft = new VendorTradeRequest(null, Buyer, Vendor, direction, entry.Id, 1, null, 0, Tick);

            Assert.That(trade.TryQuote(draft, out var quote, out var quoteReason), Is.True, quoteReason);
            Assert.That(quote.CurrencyItemId, Is.EqualTo(Currency));
            Assert.That(quote.TotalPrice, Is.EqualTo(price));
            var request = Request(direction, entry, quote.TotalPrice);
            Assert.That(trade.TryTrade(request, out var receipt, out var reason), Is.True, reason);

            var result = world.CommittedLedger;
            Assert.That(result.Find(entry.Id).State, Is.EqualTo("test.state"));
            Assert.That(result.Find(entry.Id).Container.Id, Is.EqualTo(payer.Id));
            Assert.That(result.Get(payer.Id).CountOf(Currency), Is.EqualTo(10 - price));
            Assert.That(result.Get(source.Id).CountOf(Currency), Is.EqualTo(price));
            Assert.That(result.Get(source.Id).CountOf(Goods), Is.EqualTo(1));
            Assert.That(receipt.VendorEncounter.Observer, Is.EqualTo(Vendor));
            Assert.That(receipt.VendorEncounter.RecognizedTarget.IsValid, Is.False);
        }

        [TestCase(false, false, true, "trade.closed")]
        [TestCase(true, true, true, "trade.closed")]
        [TestCase(true, false, false, "trade.no-access")]
        public void CommitRechecksScheduleAndAccess(bool open, bool interrupted, bool access, string expected)
        {
            var entry = Insert(world.Stock, Goods, 1);
            var request = Request(TradeDirection.BuyFromVendor, entry, 7);
            Assert.That(trade.TryQuote(request, out _, out _), Is.True);

            world.IsOpen = open;
            world.IsInterrupted = interrupted;
            world.AllowsAccess = access;
            AssertRejected(request, expected);
            Assert.That(world.ExchangeAttempts, Is.Zero);
        }

        [Test]
        public void ForeignCustomerContainerIsRejectedEvenWithTheSameId()
        {
            var entry = Insert(world.Stock, Goods, 1);
            var other = new InventoryLedger(world);
            world.AccessiblePack = other.Create(PackId, InventoryKinds.Backpack, 3, 1, ContainerLocation.HeldBy(Buyer.Value));

            AssertRejected(Request(TradeDirection.BuyFromVendor, entry, 7), "trade.no-access");
            Assert.That(world.ExchangeAttempts, Is.Zero);
        }

        [TestCase(AgentAttitude.Normal, true)]
        [TestCase(AgentAttitude.Attentive, true)]
        [TestCase(AgentAttitude.Suspicious, false)]
        [TestCase(AgentAttitude.Alarmed, false)]
        [TestCase(AgentAttitude.Hostile, false)]
        public void DefaultAttitudeGateUsesAnInclusiveMaximum(AgentAttitude attitude, bool allowed)
        {
            world.Attitude = attitude;
            var request = Request(TradeDirection.BuyFromVendor, Insert(world.Stock, Goods, 1), 7);
            Assert.That(trade.TryQuote(request, out _, out var reason), Is.EqualTo(allowed));
            Assert.That(reason, Is.EqualTo(allowed ? null : "trade.attitude"));
        }

        [Test]
        public void ProfileCanChangeTheMaximumAndTradeStillRequiresCurrentAttention()
        {
            var asset = new SerializedObject(profile);
            asset.FindProperty("maximumAttitude").enumValueIndex = (int)AgentAttitude.Suspicious;
            asset.ApplyModifiedPropertiesWithoutUndo();
            world.Attitude = AgentAttitude.Suspicious;
            var entry = Insert(world.Stock, Goods, 1);
            Assert.That(trade.TryQuote(Request(TradeDirection.BuyFromVendor, entry, 7), out _, out _), Is.True);
            AssertRejected(Request(TradeDirection.BuyFromVendor, entry, 7, tick: Tick + 5), "trade.attitude");
            world.HasAttention = false;
            AssertRejected(Request(TradeDirection.BuyFromVendor, entry, 7), "trade.attitude");
        }

        [TestCase("", 7, true, "trade.bad-currency")]
        [TestCase("test.absent-currency", 7, true, "trade.bad-currency")]
        [TestCase(Currency, 7, false, "trade.unknown-item")]
        [TestCase(Currency, 0, true, "trade.bad-price")]
        [TestCase(Currency, -1, true, "trade.bad-price")]
        [TestCase(Currency, int.MaxValue, true, "trade.bad-price")]
        [TestCase(Currency, 8, true, "trade.quote-changed")]
        public void CommitRevalidatesPricesAndCatalog(string currency, int price, bool goodsInCatalog, string expected)
        {
            var entry = Insert(world.Stock, Goods, 2);
            var request = Request(TradeDirection.BuyFromVendor, entry, 14, quantity: 2);
            Assert.That(trade.TryQuote(request, out _, out _), Is.True);
            SetPrices(currency, price, 4);
            world.GoodsInCatalog = goodsInCatalog;

            AssertRejected(request, expected);
            Assert.That(world.ExchangeAttempts, Is.Zero);
        }

        [Test]
        public void CommitUsesSelectedEntryAndRejectsLostCustodyOrInsufficientQuantity()
        {
            var entry = Insert(world.Stock, Goods, 2);
            var request = Request(TradeDirection.BuyFromVendor, entry, 14, quantity: 2);
            Assert.That(trade.TryQuote(request, out _, out _), Is.True);

            Assert.That(world.Ledger.TryTake(entry, 1), Is.True);
            AssertRejected(request, "trade.entry-unavailable");
            Assert.That(world.Ledger.TryMoveAuto(entry, 1, new[] { world.Pack }), Is.True);
            Insert(world.Stock, Goods, 2);
            AssertRejected(request, "trade.entry-unavailable");
            Assert.That(world.ExchangeAttempts, Is.Zero);
        }

        [Test]
        public void InvalidEncounterBlocksExchangeBeforeAnyEffects()
        {
            var entry = Insert(world.Stock, Goods, 1);
            Insert(world.Pack, Currency, 10);
            var request = Request(TradeDirection.BuyFromVendor, entry, 7);

            world.HasDescription = false;
            AssertRejected(request, "trade.no-encounter");
            world.HasDescription = true;
            world.Description[0] = "";
            AssertRejected(request, "trade.no-encounter");
            Assert.That(world.ExchangeAttempts, Is.Zero);
        }

        [Test]
        public void InadequatePaymentRejectsAndTheSameIdCanRetryAfterFunding()
        {
            var entry = Insert(world.Stock, Goods, 1, "test.state");
            Insert(world.Pack, Currency, 6);
            var request = Request(TradeDirection.BuyFromVendor, entry, 7);

            AssertRejected(request, "trade.exchange-rejected");
            Assert.That(world.Pack.CountOf(Currency), Is.EqualTo(6));
            Assert.That(world.Stock.CountOf(Goods), Is.EqualTo(1));

            Insert(world.Pack, Currency, 1);
            Assert.That(trade.TryTrade(request, out _, out var reason), Is.True, reason);
            Assert.That(world.ExchangeAttempts, Is.EqualTo(2));
            Assert.That(world.RecordedEncounters, Has.Count.EqualTo(1));
        }

        [Test]
        public void FailedCurrencyPlacementRollsBackStagedPaymentAndGoods()
        {
            var entry = Insert(world.Pack, Goods, 2);
            Insert(world.Pack, Filler, 2);
            Insert(world.Stock, Currency, 10);
            int published = 0;
            trade.Traded += _ => published++;

            AssertRejected(Request(TradeDirection.SellToVendor, entry, 4), "trade.exchange-rejected");

            Assert.That(world.ExchangeAttempts, Is.EqualTo(1));
            Assert.That(world.Pack.CountOf(Goods), Is.EqualTo(2));
            Assert.That(world.Pack.CountOf(Currency), Is.Zero);
            Assert.That(world.Stock.CountOf(Currency), Is.EqualTo(10));
            Assert.That(world.Stock.CountOf(Goods), Is.Zero);
            Assert.That(published, Is.Zero);
        }

        [Test]
        public void SuccessfulTradeRecordsAndPublishesOnceAcrossRetriesAndRestore()
        {
            var entry = Insert(world.Stock, Goods, 1);
            Insert(world.Pack, Currency, 10);
            var request = Request(TradeDirection.BuyFromVendor, entry, 7);
            int published = 0;
            trade.Traded += receipt =>
            {
                Assert.That(world.RecordedEncounters, Has.Count.EqualTo(1));
                Assert.That(world.CommittedLedger.Get(PackId).CountOf(Goods), Is.EqualTo(1));
                Assert.That(receipt.VendorEncounter.EncounterId, Is.EqualTo("vendor-trade:" + request.TradeId));
                published++;
            };
            world.DuringExchange = () =>
            {
                Assert.That(trade.TryTrade(request, out _, out var reentrantReason), Is.False);
                Assert.That(reentrantReason, Is.EqualTo("trade.in-progress"));
            };

            Assert.That(trade.TryTrade(request, out _, out var reason), Is.True, reason);
            world.Description[0] = "test.changed";
            world.IsOpen = false;
            var later = Request(TradeDirection.BuyFromVendor, entry, 7, tick: Tick + 50);
            Assert.That(trade.TryTrade(later, out var replay, out reason), Is.True, reason);
            Assert.That(replay.Request.Tick, Is.EqualTo(Tick));
            Assert.That(replay.VendorEncounter.DescriptionTags[0], Is.EqualTo("test.appearance"));
            Assert.That(trade.TryTrade(Request(TradeDirection.BuyFromVendor, entry, 14, quantity: 2),
                out _, out reason), Is.False);
            Assert.That(reason, Is.EqualTo("trade.id-conflict"));

            var restored = CreateTrade(trade.CaptureCompletedTrades());
            restored.Traded += _ => published++;
            Assert.That(restored.TryTrade(later, out var restoredReceipt, out reason), Is.True, reason);
            Assert.That(restoredReceipt.VendorEncounter.EncounterId, Is.EqualTo(replay.VendorEncounter.EncounterId));
            Assert.That(world.ExchangeAttempts, Is.EqualTo(1));
            Assert.That(world.RecordedEncounters, Has.Count.EqualTo(1));
            Assert.That(published, Is.EqualTo(1));
        }

        private void AssertRejected(VendorTradeRequest request, string expected)
        {
            Assert.That(trade.TryTrade(request, out _, out var reason), Is.False);
            Assert.That(reason, Is.EqualTo(expected));
            Assert.That(world.CommittedLedger, Is.Null);
            Assert.That(world.RecordedEncounters, Is.Empty);
            Assert.That(trade.CaptureCompletedTrades(), Is.Empty);
        }

        private ItemEntry Insert(GridContainer container, string item, int quantity, string state = null)
        {
            Assert.That(world.Ledger.TryInsert(item, quantity, new[] { container }, state), Is.True);
            foreach (var entry in container.Entries)
                if (entry.ItemId == item && entry.State == state) return entry;
            throw new InvalidOperationException("Expected fixture entry.");
        }

        private VendorTrade CreateTrade(VendorTradeReceipt[] completed = null)
        {
            var service = new VendorTrade(world.Ledger, world, world, world, world, completed);
            service.BindVendor(Vendor, profile);
            return service;
        }

        private static VendorTradeRequest Request(TradeDirection direction, ItemEntry entry, int price, int quantity = 1,
            long tick = Tick) => new("test.transaction", Buyer, Vendor, direction, entry.Id, quantity, Currency, price, tick);

        private void SetPrices(string currency, int buy, int sell)
        {
            var asset = new SerializedObject(table);
            asset.FindProperty("id").stringValue = "test.prices";
            asset.FindProperty("currencyItemId").stringValue = currency;
            var prices = asset.FindProperty("prices");
            prices.arraySize = buy == 0 ? 1 : 2;
            WritePrice(prices.GetArrayElementAtIndex(0), TradeDirection.SellToVendor, sell);
            if (buy != 0) WritePrice(prices.GetArrayElementAtIndex(1), TradeDirection.BuyFromVendor, buy);
            asset.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WritePrice(SerializedProperty row, TradeDirection direction, int price)
        {
            row.FindPropertyRelative("itemId").stringValue = Goods;
            row.FindPropertyRelative("direction").enumValueIndex = (int)direction;
            row.FindPropertyRelative("unitPrice").intValue = price;
        }
    }
}
