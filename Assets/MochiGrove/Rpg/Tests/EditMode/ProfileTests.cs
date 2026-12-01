using System;
using System.Collections.Generic;
using System.IO;
using MochiGrove.Rpg.Runtime;
using MochiGrove.Rpg.Unity;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.Rpg.Tests.EditMode
{
    public sealed class ProfileTests
    {
        private ItemDefinition item;
        private Dictionary<string, ItemDefinition> catalog;
        private string directory;

        [SetUp]
        public void SetUp()
        {
            item = ScriptableObject.CreateInstance<ItemDefinition>();
            var fields = new SerializedObject(item);
            fields.FindProperty("stableId").stringValue = "test.scroll";
            fields.FindProperty("displayName").stringValue = "Scroll";
            fields.FindProperty("stackLimit").intValue = 3;
            fields.ApplyModifiedPropertiesWithoutUndo();
            catalog = new Dictionary<string, ItemDefinition> { [item.Id] = item };
            directory = Path.Combine(Path.GetTempPath(), "MochiRpgTest-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(item);
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [Test]
        public void FullGrantSpansStacksAndFailedGrantLeavesSlotsAndHistoryIntact()
        {
            var profile = new PlayerProfile(catalog, 2);
            int notifications = 0;
            profile.Changed += () => notifications++;
            Assert.That(profile.TryGrant(new GrantItem("table.a", item.Id, 4)), Is.EqualTo(GrantResult.Granted));
            Assert.That(profile.Slots[0].Quantity, Is.EqualTo(3));
            Assert.That(profile.Slots[1].Quantity, Is.EqualTo(1));
            Assert.That(profile.TryGrant(new GrantItem("quest.a", item.Id, 3)), Is.EqualTo(GrantResult.InventoryFull));
            Assert.That(profile.HasCollected("quest.a"), Is.False);
            Assert.That(profile.Slots[1].Quantity, Is.EqualTo(1));
            Assert.That(profile.TryGrant(new GrantItem("quest.a", item.Id, 2)), Is.EqualTo(GrantResult.Granted));
            Assert.That(profile.TryGrant(new GrantItem("quest.a", item.Id, 1)), Is.EqualTo(GrantResult.AlreadyCollected));
            Assert.That(notifications, Is.EqualTo(2));
            Assert.That(profile.Slots[1].Quantity, Is.EqualTo(3));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void InvalidQuantityNeverConsumesSource(int count)
        {
            var profile = new PlayerProfile(catalog, 20);
            Assert.That(profile.TryGrant(new GrantItem("table", item.Id, count)), Is.EqualTo(GrantResult.InvalidRequest));
            Assert.That(profile.TryGrant(new GrantItem("table", "unknown", 1)), Is.EqualTo(GrantResult.UnknownItem));
            Assert.That(profile.HasCollected("table"), Is.False);
            Assert.That(profile.Slots, Is.Empty);
        }

        [Test]
        public void TwoInstancesOfOnePrefabUseIndependentIdsAndRestoreTheirAppearance()
        {
            var template = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MochiGrove/Rpg/Prefabs/ItemPickup.prefab");
            Assert.That(template, Is.Not.Null);
            var a = UnityEngine.Object.Instantiate(template);
            var b = UnityEngine.Object.Instantiate(template);
            try
            {
                var first = ConfigurePickup(a, "pickup.a");
                var second = ConfigurePickup(b, "pickup.b");
                var profile = new PlayerProfile(catalog, 20);
                Assert.That(first.Collect(profile), Is.EqualTo(GrantResult.Granted));
                Assert.That(second.Presentation.activeSelf, Is.True);
                var restored = new PlayerProfile(catalog, 20, profile.Capture());
                first.Presentation.SetActive(true);
                first.Refresh(restored);
                Assert.That(first.Presentation.activeSelf, Is.False);
                Assert.That(second.Collect(restored), Is.EqualTo(GrantResult.Granted));
                Assert.That(restored.Slots[0].Quantity, Is.EqualTo(2));
                Assert.That(second.Presentation.activeSelf, Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(a);
                UnityEngine.Object.DestroyImmediate(b);
            }
        }

        private ItemPickup ConfigurePickup(GameObject instance, string source)
        {
            var pickup = instance.GetComponent<ItemPickup>();
            var fields = new SerializedObject(pickup);
            fields.FindProperty("sourceId").stringValue = source;
            fields.FindProperty("item").objectReferenceValue = item;
            fields.ApplyModifiedPropertiesWithoutUndo();
            return pickup;
        }

        [Test]
        public void CatalogRejectsDuplicateStableIds()
        {
            var asset = ScriptableObject.CreateInstance<ItemCatalog>();
            try
            {
                var fields = new SerializedObject(asset);
                var items = fields.FindProperty("items");
                items.arraySize = 2;
                items.GetArrayElementAtIndex(0).objectReferenceValue = item;
                items.GetArrayElementAtIndex(1).objectReferenceValue = item;
                fields.ApplyModifiedPropertiesWithoutUndo();
                Assert.Throws<InvalidOperationException>(() => asset.BuildIndex());
            }
            finally { UnityEngine.Object.DestroyImmediate(asset); }
        }

        [Test]
        public void AtomicSaveReloadAndRecoveredBackupKeepBothHalvesOfTheTransaction()
        {
            var profile = new PlayerProfile(catalog, 20);
            using (var store = new JsonProfileStore(directory))
            {
                Assert.That(store.Load(), Is.Null);
                profile.TryGrant(new GrantItem("table.a", item.Id, 1));
                store.Save(profile.Capture());
                profile.TryGrant(new GrantItem("table.b", item.Id, 1));
                store.Save(profile.Capture());
            }
            using (var store = new JsonProfileStore(directory))
            {
                var restored = new PlayerProfile(catalog, 20, store.Load());
                Assert.That(restored.HasCollected("table.b"), Is.True);
                Assert.That(restored.Slots[0].Quantity, Is.EqualTo(2));
            }

            string path = Path.Combine(directory, "profile.json");
            File.WriteAllText(path, "{}");
            using (var store = new JsonProfileStore(directory))
            {
                var restored = new PlayerProfile(catalog, 20, store.Load());
                Assert.That(store.RecoveredBackup, Is.True);
                Assert.That(restored.HasCollected("table.a"), Is.True);
                Assert.That(restored.HasCollected("table.b"), Is.False);
                Assert.That(restored.Slots[0].Quantity, Is.EqualTo(1));
                store.Save(restored.Capture());
            }
            Assert.That(Directory.GetFiles(directory, "*.corrupt-*"), Has.Length.EqualTo(1));
        }

        [Test]
        public void CorruptAndUnsupportedSavesArePreserved()
        {
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "profile.json");
            File.WriteAllText(path, "{}");
            File.WriteAllText(path + ".bak", "{}");
            using (var store = new JsonProfileStore(directory)) Assert.Throws<InvalidDataException>(() => store.Load());
            const string future = "{\"schemaVersion\":999,\"slots\":[],\"collectedSources\":[]}";
            File.WriteAllText(path, future);
            using (var store = new JsonProfileStore(directory)) Assert.Throws<NotSupportedException>(() => store.Load());
            Assert.That(File.ReadAllText(path), Is.EqualTo(future));
            Assert.That(File.ReadAllText(path + ".bak"), Is.EqualTo("{}"));
        }

        [Test]
        public void DeliveryCompletesOnceAndNeverTakesAPartialStackOnFailure()
        {
            var quest = ScriptableObject.CreateInstance<DeliveryQuest>();
            try
            {
                var fields = new SerializedObject(quest);
                fields.FindProperty("stableId").stringValue = "quest.test";
                fields.FindProperty("requiredItem").objectReferenceValue = item;
                fields.FindProperty("quantity").intValue = 4;
                fields.ApplyModifiedPropertiesWithoutUndo();
                var profile = new PlayerProfile(catalog, 20);
                Assert.That(profile.TryDeliver(quest), Is.EqualTo(QuestChangeResult.NotActive));
                Assert.That(profile.TryAccept(quest), Is.EqualTo(QuestChangeResult.Applied));
                Assert.That(profile.TryGrant(new GrantItem("table.first", item.Id, 3)), Is.EqualTo(GrantResult.Granted));
                Assert.That(profile.TryDeliver(quest), Is.EqualTo(QuestChangeResult.MissingItem));
                Assert.That(profile.Slots[0].Quantity, Is.EqualTo(3));
                Assert.That(profile.GetQuestState(quest.Id), Is.EqualTo(QuestState.Active));
                Assert.That(profile.TryGrant(new GrantItem("table.extra", item.Id, 2)), Is.EqualTo(GrantResult.Granted));
                ProfileSnapshot published = null;
                int notifications = 0;
                profile.Changed += () => { published = profile.Capture(); notifications++; };
                Assert.That(profile.TryDeliver(quest), Is.EqualTo(QuestChangeResult.Applied));
                Assert.That(profile.TryDeliver(quest), Is.EqualTo(QuestChangeResult.AlreadyCompleted));
                Assert.That(notifications, Is.EqualTo(1));
                Assert.That(published.quests[0].State, Is.EqualTo(QuestState.Completed));
                Assert.That(published.slots, Has.Length.EqualTo(1));
                Assert.That(published.slots[0].Quantity, Is.EqualTo(1));
                Assert.That(published.collectedSources, Has.Length.EqualTo(2));
            }
            finally { UnityEngine.Object.DestroyImmediate(quest); }
        }

        [Test]
        public void VersionOneSaveMigratesOnWriteWithUnchangedItemsAndPickupHistory()
        {
            Directory.CreateDirectory(directory);
            const string json = "{\"schemaVersion\":1,\"slots\":[{\"itemId\":\"test.scroll\",\"quantity\":2}],\"collectedSources\":[\"table.a\"]}";
            string file = Path.Combine(directory, "profile.json");
            File.WriteAllText(file, json);
            using (var store = new JsonProfileStore(directory))
            {
                var profile = new PlayerProfile(catalog, 20, store.Load());
                Assert.That(profile.Slots[0].Quantity, Is.EqualTo(2));
                Assert.That(profile.HasCollected("table.a"), Is.True);
                Assert.That(profile.Capture().quests, Is.Empty);
                Assert.That(File.ReadAllText(file), Is.EqualTo(json));
                store.Save(profile.Capture());
            }
            using (var store = new JsonProfileStore(directory))
                Assert.That(store.Load().schemaVersion, Is.EqualTo(2));
            Assert.That(File.ReadAllText(file + ".bak"), Is.EqualTo(json));
        }

        [Test]
        public void UnknownItemRejectsWholeProfile()
        {
            var snapshot = new ProfileSnapshot
            {
                schemaVersion = 1, slots = new[] { new ItemStack("unknown", 1) }, collectedSources = new[] { "table.a" }
            };
            Assert.Throws<InvalidDataException>(() => new PlayerProfile(catalog, 20, snapshot));
        }

        [Test]
        public void FailedDiskWriteRetainsSnapshotAndRetriesWithoutAnotherGrant()
        {
            var profile = new PlayerProfile(catalog, 20);
            var store = new JsonProfileStore(directory);
            store.Load();
            string blocked = Path.Combine(directory, "profile.json.tmp");
            Directory.CreateDirectory(blocked);
            using (var queue = new ProfileSaveQueue(store))
            {
                Assert.That(profile.TryGrant(new GrantItem("table", item.Id, 1)), Is.EqualTo(GrantResult.Granted));
                queue.Enqueue(profile.Capture());
                queue.Drain();
                Assert.That(queue.Error, Is.Not.Null);
                Assert.That(queue.Dirty, Is.True);
                Assert.That(profile.HasCollected("table"), Is.True);
                Directory.Delete(blocked);
                queue.Retry();
                queue.Drain();
                Assert.That(queue.Error, Is.Null);
                Assert.That(queue.Dirty, Is.False);
            }
            using (var reloaded = new JsonProfileStore(directory)) Assert.That(reloaded.Load().slots[0].Quantity, Is.EqualTo(1));
        }
    }
}
