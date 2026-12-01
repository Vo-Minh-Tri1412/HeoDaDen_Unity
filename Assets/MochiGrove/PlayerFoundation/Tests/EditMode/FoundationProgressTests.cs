using System;
using System.IO;
using System.Linq;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Tests.EditMode
{
    public sealed class FoundationProgressTests
    {
        private FoundationCatalog Catalog => AssetDatabase.LoadAssetAtPath<FoundationCatalog>(
            "Assets/MochiGrove/PlayerFoundation/Authoring/StarterCatalog.asset");

        [Test]
        public void TwoSessionsStartIndependentlyAndEquipmentPreviewMatchesRealModifier()
        {
            Assert.That(Catalog, Is.Not.Null);
            var player = new FoundationProgress(Catalog);
            var other = new FoundationProgress(Catalog);
            float health = player.Stats.MaxHealth;
            var predicted = player.Preview("armor.field-coat");
            Assert.That(predicted.MaxHealth, Is.GreaterThan(health));
            Assert.That(player.Equip("armor.field-coat"), Is.EqualTo(PlayerCommandResult.Ok));
            Assert.That(player.Stats.MaxHealth, Is.EqualTo(predicted.MaxHealth));
            Assert.That(player.Stats.Defense, Is.EqualTo(predicted.Defense));
            Assert.That(other.Stats.MaxHealth, Is.EqualTo(health));
            Assert.That(other.Count("armor.field-coat"), Is.EqualTo(1));
            Assert.That(player.Unequip(EquipmentSlot.Body), Is.EqualTo(PlayerCommandResult.Ok));
            Assert.That(player.Count("armor.field-coat"), Is.EqualTo(1));
            Assert.That(player.Stats.MaxHealth, Is.EqualTo(health));
            Assert.That(player.Stats.Defense, Is.Zero);
        }

        [Test]
        public void FullBagCannotUnequipOrLoseTheModifier()
        {
            var tuning = UnityEngine.Object.Instantiate(Catalog);
            try
            {
                var snapshot = Snapshot();
                snapshot.inventory = new[] { new FoundationStack("food.travel-ration", 20) };
                snapshot.equipment = new[] { new FoundationGear(EquipmentSlot.Body, "armor.field-coat") };
                var fields = new SerializedObject(tuning);
                fields.FindProperty("capacity").intValue = 2;
                fields.ApplyModifiedPropertiesWithoutUndo();
                var player = new FoundationProgress(tuning, snapshot);
                Assert.That(player.Unequip(EquipmentSlot.Body), Is.EqualTo(PlayerCommandResult.Full));
                Assert.That(player.Equipped(EquipmentSlot.Body), Is.EqualTo("armor.field-coat"));
                Assert.That(player.Count("armor.field-coat"), Is.Zero);
                Assert.That(player.Stats.Defense, Is.GreaterThan(0));
            }
            finally { UnityEngine.Object.DestroyImmediate(tuning); }
        }

        [Test]
        public void UnlockAndHotbarRoundTripWithEquipmentAndNeeds()
        {
            var player = new FoundationProgress(Catalog);
            Assert.That(player.Assign(4, HotbarKind.Spell, "ice-drawn-focused-v1"), Is.EqualTo(PlayerCommandResult.Locked));
            Assert.That(player.Unlock("ice-drawn-focused-v1"), Is.EqualTo(PlayerCommandResult.Ok));
            Assert.That(player.Count("skill.insight"), Is.EqualTo(1));
            Assert.That(player.Unlock("ice-drawn-focused-v1"), Is.EqualTo(PlayerCommandResult.Ok));
            Assert.That(player.Count("skill.insight"), Is.EqualTo(1));
            Assert.That(player.Assign(4, HotbarKind.Spell, "ice-drawn-focused-v1"), Is.EqualTo(PlayerCommandResult.Ok));
            player.SelectSlot(4);
            player.Equip("armor.field-coat");
            var snapshot = Snapshot();
            snapshot.seconds = 11.633333940058947;
            player.CaptureInto(snapshot);
            string root = Path.Combine(Path.GetTempPath(), "foundation-tests-" + Guid.NewGuid().ToString("N"));
            try
            {
                using (var store = new FoundationSaveStore(root))
                {
                    Assert.That(store.Load(), Is.Null);
                    store.Queue(snapshot);
                    store.Drain();
                    Assert.That(store.Error, Is.Null);
                }
                using (var store = new FoundationSaveStore(root))
                {
                    var loaded = store.Load();
                    var renewed = new FoundationProgress(Catalog, loaded);
                    Assert.That(loaded.hunger, Is.EqualTo(snapshot.hunger));
                    Assert.That(loaded.seconds, Is.EqualTo(snapshot.seconds).Within(1e-12));
                    Assert.That(renewed.ActiveSpell, Is.EqualTo("ice-drawn-focused-v1"));
                    Assert.That(renewed.Equipped(EquipmentSlot.Body), Is.EqualTo("armor.field-coat"));
                    Assert.That(renewed.Binding(4).id, Is.EqualTo("ice-drawn-focused-v1"));
                }
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    foreach (string file in Directory.GetFiles(root)) File.Delete(file);
                    Directory.Delete(root);
                }
            }
        }

        [Test]
        public void CoatMitigatesColdAndRestAdvancesTheSameWorldTime()
        {
            var player = new FoundationProgress(Catalog);
            var bare = new FoundationVitals(Catalog, null);
            bare.Tick(4, false, 100, false, player.Stats);
            player.Equip("armor.field-coat");
            var clothed = new FoundationVitals(Catalog, null);
            clothed.Tick(4, false, 100, false, player.Stats);
            Assert.That(clothed.Warmth, Is.GreaterThan(bare.Warmth));
            player.Unequip(EquipmentSlot.Body);
            var stripped = new FoundationVitals(Catalog, null);
            stripped.Tick(4, false, 100, false, player.Stats);
            Assert.That(stripped.Warmth, Is.EqualTo(bare.Warmth));
            float before = clothed.Rest;
            clothed.Tick(8, true, 0, true, player.Stats);
            Assert.That(clothed.Rest, Is.GreaterThan(before));
            Assert.That(clothed.Seconds, Is.EqualTo(12));
        }

        private FoundationSnapshot Snapshot()
        {
            var player = new FoundationProgress(Catalog);
            var value = new FoundationSnapshot
            {
                schemaVersion = 1, mana = 67, health = 80, hunger = 65, thirst = 55, warmth = 90, rest = 50,
                cooldowns = Array.Empty<FoundationCooldown>()
            };
            player.CaptureInto(value);
            return value;
        }
    }
}
