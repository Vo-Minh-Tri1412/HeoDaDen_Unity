using System;
using System.IO;
using System.Linq;
using MochiGrove.PlayerFoundation.Contracts;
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

        [Test]
        public void FullBagLeavesTheWholeCorpseLootAndRepeatedHitsDoNotRefillIt()
        {
            var limited = Object.Instantiate(catalog);
            try
            {
                var fields = new SerializedObject(limited);
                fields.FindProperty("starterInventory").arraySize = 0;
                fields.FindProperty("capacity").intValue = 1;
                fields.ApplyModifiedPropertiesWithoutUndo();
                var inventory = new FoundationProgress(limited);
                var mission = new MissionSession(tuning, default, default);
                var rule = mission.Expedition;
                var supplies = new ExpeditionSupplies(inventory, rule, tuning.expedition);
                var corpse = rule.State.wildlife[0];
                Assert.That(inventory.TryExchange(Array.Empty<FoundationStack>(), new[] { new FoundationStack(Hide, 5) }),
                    Is.EqualTo(PlayerCommandResult.Ok));
                rule.Hit(corpse.id, 100, 0);
                Assert.That(supplies.Pickup(corpse), Is.False);
                Assert.That(inventory.Count(Raw), Is.Zero);
                Assert.That(inventory.Count(Hide), Is.EqualTo(5));
                Assert.That(corpse.remaining.Length, Is.EqualTo(2));
                Assert.That(rule.Hit(corpse.id, 100, 0), Is.Zero);
                var restored = new MissionSession(tuning, default, default, mission.Capture());
                Assert.That(restored.Expedition.Animal(corpse.id).remaining.Length, Is.EqualTo(2));
            }
            finally { Object.DestroyImmediate(limited); }
        }

        [Test]
        public void ColdEggKeepsFreshnessAndLosesScentWhileEatingChangesTitanNeeds()
        {
            var warm = new MissionSession(tuning, default, default).Expedition;
            var cold = new MissionSession(tuning, default, default).Expedition;
            cold.ChillEgg();
            Assert.That(cold.Scent, Is.LessThan(warm.Scent));
            cold.Tick(10, true);
            warm.Tick(10, true);
            Assert.That(cold.State.eggFreshness, Is.GreaterThan(warm.State.eggFreshness));
            Assert.That(cold.State.eggC, Is.GreaterThan(tuning.expedition.coldEggC));
            warm.State.titanHunger = 30;
            float strength = warm.Attraction;
            warm.EatEgg(true, 10);
            Assert.That(warm.Attraction, Is.LessThan(strength));
            Assert.That(warm.State.titanRestUntil, Is.GreaterThan(10));
            warm.EatEgg(false, 10);
            Assert.That(warm.State.eggsEatenByWildlife, Is.EqualTo(1));
        }

        [Test]
        public void V1MigratesWithoutChangingOriginalFactsAndSnapshotIsDetached()
        {
            var baseline = new MissionSession(tuning, default, default).Capture();
            baseline.schemaVersion = MissionSnapshot.PreviousVersion;
            baseline.expedition = null;
            baseline.knowsSchedules = true;
            var loaded = new MissionSession(tuning, default, default, baseline);
            Assert.That(loaded.Capture().schemaVersion, Is.EqualTo(MissionSnapshot.Version));
            Assert.That(loaded.Capture().knowsSchedules, Is.True);
            Assert.That(baseline.expedition, Is.Null);
            Assert.That(loaded.Capture().expedition.wildlife.All(animal => animal.health > 0));
            var copy = loaded.Capture();
            copy.expedition.wildlife[0].health = 0;
            Assert.That(loaded.Capture().expedition.wildlife[0].health, Is.GreaterThan(0));
        }

        [Test]
        public void MountCargoIsSeparateAndBackpackLocationGatesPersonalAccessAndTransfers()
        {
            var mission = new MissionSession(tuning, default, default);
            var bag = new FoundationProgress(catalog);
            var supplies = new ExpeditionSupplies(bag, mission.Expedition, tuning.expedition);
            mission.Expedition.Hit(mission.Expedition.State.wildlife[0].id, 100, 0);
            mission.Expedition.State.backpack = BackpackLocation.Mount;
            Assert.That(supplies.Personal, Is.Empty);
            Assert.That(supplies.Pickup(mission.Expedition.State.wildlife[0]), Is.True);
            Assert.That(supplies.Transfer(Hide, true), Is.False);
            mission.Expedition.State.backpack = BackpackLocation.Worn;
            Assert.That(supplies.Transfer(Hide, true), Is.True);
            Assert.That(bag.Count(Hide), Is.Zero);
            Assert.That(supplies.Cargo.Single().id, Is.EqualTo(Hide));
            Assert.That(supplies.Transfer(Hide, false), Is.True);
            Assert.That(bag.Count(Hide), Is.EqualTo(1));
            Assert.That(supplies.Cargo, Is.Empty);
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
                    mission.CollectSchedules();
                    store.Save(mission);
                }
                string primary = Path.Combine(directory, "mission.json");
                var damaged = JsonUtility.FromJson<MissionSnapshot>(File.ReadAllText(primary));
                damaged.expedition.cargo = new[] { new SupplyStack("unknown.item.id", 1) };
                File.WriteAllText(primary, JsonUtility.ToJson(damaged));
                using (var store = new MissionStore(directory))
                {
                    var restored = store.Load(tuning, default, default, loaded =>
                        _ = new ExpeditionSupplies(new FoundationProgress(catalog), loaded.Expedition, tuning.expedition));
                    Assert.That(restored.Capture().knowsSchedules, Is.False);
                    Assert.That(restored.Capture().expedition.cargo, Is.Empty);
                }
            }
            finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        }
    }
}
