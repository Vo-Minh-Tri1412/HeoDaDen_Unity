using System;
using System.IO;
using System.Linq;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Integration;
using MochiGrove.TitanMission.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Tests.EditMode
{
    public sealed class ExpeditionTests
    {
        private const string Content = "Assets/MochiGrove/TitanMission/Content/";
        private MissionTuning tuning;
        private FoundationCatalog catalog;
        private const string Hide = "mission.hide";
        private const string Raw = "mission.raw-meat";

        [SetUp]
        public void SetUp()
        {
            tuning = AssetDatabase.LoadAssetAtPath<MissionTuning>(Content + "MissionTuning.asset");
            catalog = AssetDatabase.LoadAssetAtPath<FoundationCatalog>(Content + "ExpeditionCatalog.asset");
            Assert.That(tuning && tuning.expedition && catalog, Is.True);
        }

        private static readonly Vector2Int Saddle = new(4, 3);

        private FoundationProgress Bag(FoundationCatalog source, bool starter = true)
        {
            var bag = starter ? PlayerInventory.Starter(source, Vector3.zero)
                : new PlayerInventory(PlayerInventory.CreateNew(new FoundationItemCatalog(source.Items), source.BodyGrid, source.BackpackGrid, true, Vector3.zero));
            return new FoundationProgress(source, bag);
        }

        [Test]
        public void FullBagLeavesTheWholeCorpseLootAndRepeatedHitsDoNotRefillIt()
        {
            var inventory = Bag(catalog, starter: false);
            var mission = new MissionSession(tuning, default, default);
            var rule = mission.Expedition;
            var supplies = new ExpeditionSupplies(inventory, rule, tuning.expedition, Saddle);
            var corpse = rule.State.wildlife[0];
            var ledger = inventory.Bag.Ledger;
            foreach (var container in inventory.Bag.Personal())
                while (container.TryFindSpace(ledger.Spec(Hide), out _, out _, out _))
                    ledger.TryInsert(Hide, 1, new[] { container }, Guid.NewGuid().ToString("N"));
            int hides = inventory.Count(Hide);
            rule.Hit(corpse.id, 100, 0);
            Assert.That(supplies.Pickup(corpse), Is.False);
            Assert.That(inventory.Count(Raw), Is.Zero);
            Assert.That(inventory.Count(Hide), Is.EqualTo(hides));
            Assert.That(corpse.remaining.Length, Is.EqualTo(2));
            Assert.That(rule.Hit(corpse.id, 100, 0), Is.Zero);
            var restored = new MissionSession(tuning, default, default, mission.Capture());
            Assert.That(restored.Expedition.Animal(corpse.id).remaining.Length, Is.EqualTo(2));
        }

        [Test]
        public void V1MigratesWithoutChangingOriginalFactsAndSnapshotIsDetached()
        {
            var baseline = new MissionSession(tuning, default, default).Capture();
            baseline.schemaVersion = MissionSnapshot.PreviousVersion;
            baseline.expedition = null;
            baseline.clock = 12;
            var loaded = new MissionSession(tuning, default, default, baseline);
            Assert.That(loaded.Capture().schemaVersion, Is.EqualTo(MissionSnapshot.Version));
            Assert.That(loaded.Capture().clock, Is.EqualTo(12));
            Assert.That(baseline.expedition, Is.Null);
            Assert.That(loaded.Capture().expedition.wildlife.All(animal => animal.health > 0));
            var copy = loaded.Capture();
            copy.expedition.wildlife[0].health = 0;
            Assert.That(loaded.Capture().expedition.wildlife[0].health, Is.GreaterThan(0));
        }

        [Test]
        public void BackpackOnHorseLeavesOnlyPocketsAndSaddlebagIsSeparate()
        {
            var mission = new MissionSession(tuning, default, default);
            var bag = Bag(catalog, starter: false);
            var supplies = new ExpeditionSupplies(bag, mission.Expedition, tuning.expedition, Saddle);
            Assert.That(supplies.PersonalAccess, Is.True);
            bag.Bag.GiveBackpack(ExpeditionSupplies.HorseHolder);
            Assert.That(supplies.PersonalAccess, Is.False);
            Assert.That(supplies.BackpackOnHorse, Is.True);
            mission.Expedition.Hit(mission.Expedition.State.wildlife[0].id, 100, 0);
            // Loot still fits in the 2x2 pockets but never enters the backpack hanging on the horse.
            Assert.That(supplies.Pickup(mission.Expedition.State.wildlife[0]), Is.True);
            Assert.That(bag.Bag.Backpack.IsEmpty, Is.True);
            Assert.That(supplies.StoreOnHorse(), Is.True);
            Assert.That(supplies.Saddlebag.IsEmpty, Is.False);
            Assert.That(supplies.TakeFromHorse(), Is.True);
            Assert.That(supplies.Ledger.CarriedMass(ExpeditionSupplies.HorseHolder), Is.EqualTo(0).Within(.001f));
        }

        [Test]
        public void LootIsTransferredOnceWhenTheLedgerNotifiesBeforeTheCorpseUpdates()
        {
            var mission = new MissionSession(tuning, default, default);
            var inventory = Bag(catalog, starter: false);
            var supplies = new ExpeditionSupplies(inventory, mission.Expedition, tuning.expedition, Saddle);
            var corpse = mission.Expedition.State.wildlife[0];
            mission.Expedition.Hit(corpse.id, 100, 0);
            var expected = corpse.remaining.ToArray();
            int notifications = 0;
            supplies.Ledger.Changed += () =>
            {
                notifications++;
                Assert.That(supplies.Pickup(corpse), Is.False);
            };

            Assert.That(supplies.Pickup(corpse), Is.True);
            Assert.That(notifications, Is.EqualTo(1));
            Assert.That(corpse.remaining, Is.Empty);
            Assert.That(supplies.Pickup(corpse), Is.False);
            foreach (var stack in expected)
                Assert.That(inventory.Count(stack.id), Is.EqualTo(stack.quantity));
        }

        [Test]
        public void InvalidPrimaryPayloadUsesBackupBelowTheMissionStoreBoundary()
        {
            string directory = Path.Combine(Path.GetTempPath(), "MochiGrove-expedition-" + Guid.NewGuid().ToString("N"));
            try
            {
                using (var store = new MissionStore(directory))
                {
                    var mission = new MissionSession(tuning, default, default);
                    store.Save(mission);
                    mission.Advance(5);
                    store.Save(mission);
                }
                string primary = Path.Combine(directory, "mission.json");
                var damaged = JsonUtility.FromJson<MissionSnapshot>(File.ReadAllText(primary));
                damaged.witnesses.Add(new WitnessFact { id = "unknown-witness" });
                File.WriteAllText(primary, JsonUtility.ToJson(damaged));
                using (var store = new MissionStore(directory))
                {
                    var restored = store.Load(tuning, default, default, (loaded, changes) =>
                        _ = new ExpeditionSupplies(Bag(catalog), loaded.Expedition, tuning.expedition, Saddle));
                    Assert.That(restored.Capture().clock, Is.Zero);
                }
            }
            finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        }
    }
}
