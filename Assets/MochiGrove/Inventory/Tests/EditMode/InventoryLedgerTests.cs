using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Inventory.Tests
{
    public sealed class InventoryLedgerTests
    {
        private sealed class Catalog : IItemCatalog
        {
            private readonly Dictionary<string, ItemSpec> specs = new()
            {
                ["ration"] = new ItemSpec("ration", 1, 1, 5, .3f),
                ["egg"] = new ItemSpec("egg", 2, 2, 1, 9f),
                ["rope"] = new ItemSpec("rope", 2, 1, 1, 1f),
            };
            public bool TryGetSpec(string itemId, out ItemSpec spec) => specs.TryGetValue(itemId, out spec);
        }

        private static (InventoryLedger ledger, GridContainer body, GridContainer pack) Make()
        {
            var ledger = new InventoryLedger(new Catalog());
            var body = ledger.Create("body", InventoryKinds.Body, 2, 2, ContainerLocation.HeldBy("player"));
            var pack = ledger.Create("pack", InventoryKinds.Backpack, 4, 3, ContainerLocation.HeldBy("player"));
            return (ledger, body, pack);
        }

        [Test]
        public void BulkyItemFillsAllFourBodySlots()
        {
            var (ledger, body, _) = Make();
            Assert.IsTrue(ledger.TryInsert("egg", 1, new[] { body }, "egg-object"));
            Assert.IsFalse(ledger.TryInsert("ration", 1, new[] { body }));
            Assert.AreEqual(0, ledger.Count("ration", new[] { body }));
        }

        [Test]
        public void StacksFillBeforeTakingNewCells()
        {
            var (ledger, body, _) = Make();
            Assert.IsTrue(ledger.TryInsert("ration", 7, new[] { body }));
            Assert.AreEqual(2, body.Entries.Count);
            Assert.IsTrue(ledger.TryInsert("ration", 3, new[] { body }));
            Assert.AreEqual(2, body.Entries.Count);
            Assert.AreEqual(10, ledger.Count("ration", new[] { body }));
        }

        [Test]
        public void RotationLetsLongItemFitTallSpace()
        {
            var ledger = new InventoryLedger(new Catalog());
            var column = ledger.Create("column", "test", 1, 2, ContainerLocation.HeldBy("player"));
            Assert.IsTrue(ledger.TryInsert("rope", 1, new[] { column }));
            Assert.IsTrue(column.Entries[0].Rotated);
        }

        [Test]
        public void FailedExchangeLeavesInventoryUntouched()
        {
            var (ledger, body, _) = Make();
            ledger.TryInsert("ration", 4, new[] { body });
            ledger.TryInsert("rope", 1, new[] { body });
            bool ok = ledger.TryExchange(new[] { ("ration", 1) }, new[] { ("egg", 1) }, new[] { body });
            Assert.IsFalse(ok);
            Assert.AreEqual(4, ledger.Count("ration", new[] { body }));
            Assert.AreEqual(1, ledger.Count("rope", new[] { body }));
        }

        [Test]
        public void PartialInsertReportsStoredCount()
        {
            var (ledger, body, _) = Make();
            Assert.AreEqual(20, ledger.Insert("ration", 25, new[] { body }));
        }

        [Test]
        public void MoveMergesOntoEqualStackAndSplits()
        {
            var (ledger, body, pack) = Make();
            ledger.TryInsert("ration", 3, new[] { body });
            ledger.TryInsert("ration", 1, new[] { pack });
            var source = body.Entries[0];
            Assert.IsTrue(ledger.TryMove(source, 2, pack, 0, 0, false));
            Assert.AreEqual(1, ledger.Count("ration", new[] { body }));
            Assert.AreEqual(3, ledger.Count("ration", new[] { pack }));
            Assert.IsTrue(ledger.TryMove(pack.Entries[0], 1, pack, 3, 2, false));
            Assert.AreEqual(2, pack.Entries.Count);
        }

        [Test]
        public void StatefulItemsNeverStack()
        {
            var (ledger, _, pack) = Make();
            Assert.IsTrue(ledger.TryInsert("ration", 1, new[] { pack }, "a"));
            Assert.IsTrue(ledger.TryInsert("ration", 1, new[] { pack }, "b"));
            Assert.AreEqual(2, pack.Entries.Count);
        }

        [Test]
        public void SnapshotRoundTripDropsUnknownItems()
        {
            var (ledger, body, pack) = Make();
            ledger.TryInsert("ration", 4, new[] { body });
            ledger.TryInsert("egg", 1, new[] { pack }, "egg-object");
            var snapshot = JsonUtility.FromJson<InventorySnapshot>(JsonUtility.ToJson(ledger.Capture()));
            snapshot.containers[0].entries = new List<EntryRecord>(snapshot.containers[0].entries)
                { new EntryRecord { itemId = "removed-item", quantity = 1 } }.ToArray();
            var restored = InventoryLedger.Restore(new Catalog(), snapshot, out var report);
            Assert.AreEqual(1, report.Dropped.Count);
            Assert.AreEqual(4, restored.Count("ration", new[] { restored.Get("body") }));
            Assert.AreEqual("egg-object", restored.Get("pack").Entries[0].State);
        }

        [Test]
        public void CarriedMassCountsOnlyHolderContainers()
        {
            var (ledger, body, pack) = Make();
            ledger.TryInsert("egg", 1, new[] { pack }, "egg");
            ledger.TryInsert("ration", 2, new[] { body });
            Assert.AreEqual(9.6f, ledger.CarriedMass("player"), .001f);
            ledger.Relocate(pack, ContainerLocation.HeldBy("horse"));
            Assert.AreEqual(.6f, ledger.CarriedMass("player"), .001f);
            Assert.AreEqual(1f, CarryLoad.Evaluate(10, 12, 40, .5f));
            Assert.Less(CarryLoad.Evaluate(30, 12, 40, .5f), 1f);
        }

        [Test]
        public void EmptyPilesArePruned()
        {
            var (ledger, body, _) = Make();
            var pile = ledger.CreatePile(Vector3.zero, 4, 4);
            ledger.TryInsert("ration", 1, new[] { pile });
            Assert.IsTrue(ledger.TryMoveAuto(pile.Entries[0], 1, new[] { body }));
            ledger.PruneEmptyPiles();
            Assert.IsFalse(ledger.Owns(pile));
        }
    }
}
