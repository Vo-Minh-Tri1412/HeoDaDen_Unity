using System;
using System.Collections.Generic;
using System.IO;

namespace MochiGrove.Rpg.Runtime
{
    public sealed class PlayerProfile
    {
        private readonly List<ItemStack> slots = new List<ItemStack>();
        private readonly HashSet<string> collected = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> limits = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, QuestState> quests = new SortedDictionary<string, QuestState>(StringComparer.Ordinal);
        private readonly int capacity;
        public event Action Changed;
        public IReadOnlyList<ItemStack> Slots { get; }

        public PlayerProfile(IReadOnlyDictionary<string, ItemDefinition> catalog, int capacity, ProfileSnapshot saved = null)
        {
            if (capacity < 1 || capacity > 120) throw new ArgumentOutOfRangeException(nameof(capacity));
            this.capacity = capacity;
            Slots = slots.AsReadOnly();
            foreach (var entry in catalog) limits.Add(entry.Key, entry.Value.StackLimit);
            if (saved == null) return;

            if (!saved.IsSupported || saved.slots == null ||
                saved.collectedSources == null || saved.slots.Length > capacity)
                throw new InvalidDataException("Unsupported profile version or slot data.");
            foreach (var stack in saved.slots)
            {
                if (string.IsNullOrWhiteSpace(stack.ItemId) || !limits.TryGetValue(stack.ItemId, out int limit) ||
                    stack.Quantity <= 0 || stack.Quantity > limit)
                    throw new InvalidDataException("Unknown item or invalid stack: " + stack.ItemId);
                slots.Add(stack);
            }
            foreach (string source in saved.collectedSources)
                if (!ValidId(source) || !collected.Add(source))
                    throw new InvalidDataException("Invalid or duplicate collected source.");
            if (saved.schemaVersion == ProfileSnapshot.InventoryOnlyVersion) return;
            if (saved.quests == null) throw new InvalidDataException("Missing quest progress.");
            foreach (var quest in saved.quests)
            {
                if (!ValidId(quest.QuestId) || (quest.State != QuestState.Active && quest.State != QuestState.Completed) ||
                    quests.ContainsKey(quest.QuestId))
                    throw new InvalidDataException("Invalid or duplicate quest progress.");
                quests.Add(quest.QuestId, quest.State);
            }
        }

        public bool HasCollected(string sourceId) => collected.Contains(sourceId);

        public QuestState GetQuestState(string questId) =>
            ValidId(questId) && quests.TryGetValue(questId, out var state) ? state : QuestState.NotStarted;

        public bool HasItems(string itemId, int quantity)
        {
            if (!ValidId(itemId) || quantity < 1) return false;
            foreach (var stack in slots)
            {
                if (stack.ItemId != itemId) continue;
                quantity -= stack.Quantity;
                if (quantity <= 0) return true;
            }
            return false;
        }

        public QuestChangeResult TryAccept(DeliveryQuest quest)
        {
            if (!ValidQuest(quest)) return QuestChangeResult.InvalidQuest;
            var state = GetQuestState(quest.Id);
            if (state == QuestState.Completed) return QuestChangeResult.AlreadyCompleted;
            if (state == QuestState.Active) return QuestChangeResult.AlreadyActive;
            quests.Add(quest.Id, QuestState.Active);
            Changed?.Invoke();
            return QuestChangeResult.Applied;
        }

        public QuestChangeResult TryDeliver(DeliveryQuest quest)
        {
            if (!ValidQuest(quest)) return QuestChangeResult.InvalidQuest;
            var state = GetQuestState(quest.Id);
            if (state == QuestState.Completed) return QuestChangeResult.AlreadyCompleted;
            if (state != QuestState.Active) return QuestChangeResult.NotActive;
            string itemId = quest.RequiredItem.Id;
            int remaining = quest.Quantity;
            if (!HasItems(itemId, remaining)) return QuestChangeResult.MissingItem;

            // Verify the entire transfer before consuming anything, then publish one combined change.
            for (int i = 0; i < slots.Count && remaining > 0;)
            {
                var stack = slots[i];
                if (stack.ItemId != itemId) { ++i; continue; }
                int used = Math.Min(remaining, stack.Quantity);
                remaining -= used;
                if (used == stack.Quantity) slots.RemoveAt(i);
                else slots[i++] = new ItemStack(itemId, stack.Quantity - used);
            }
            quests[quest.Id] = QuestState.Completed;
            Changed?.Invoke();
            return QuestChangeResult.Applied;
        }

        private bool ValidQuest(DeliveryQuest quest) => quest != null && ValidId(quest.Id) &&
            quest.Quantity > 0 && quest.RequiredItem != null && ValidId(quest.RequiredItem.Id) &&
            limits.ContainsKey(quest.RequiredItem.Id);

        public GrantResult TryGrant(GrantItem grant)
        {
            if (!ValidId(grant.SourceId) || !ValidId(grant.ItemId) || grant.Quantity <= 0)
                return GrantResult.InvalidRequest;
            if (!limits.TryGetValue(grant.ItemId, out int limit)) return GrantResult.UnknownItem;
            if (collected.Contains(grant.SourceId)) return GrantResult.AlreadyCollected;

            long room = (long)(capacity - slots.Count) * limit;
            foreach (var stack in slots)
                if (stack.ItemId == grant.ItemId) room += limit - stack.Quantity;
            if (room < grant.Quantity) return GrantResult.InventoryFull;

            int remaining = grant.Quantity;
            for (int i = 0; i < slots.Count && remaining > 0; i++)
            {
                var stack = slots[i];
                if (stack.ItemId != grant.ItemId) continue;
                int moved = Math.Min(remaining, limit - stack.Quantity);
                slots[i] = new ItemStack(stack.ItemId, stack.Quantity + moved);
                remaining -= moved;
            }
            while (remaining > 0)
            {
                int moved = Math.Min(remaining, limit);
                slots.Add(new ItemStack(grant.ItemId, moved));
                remaining -= moved;
            }
            collected.Add(grant.SourceId);
            Changed?.Invoke();
            return GrantResult.Granted;
        }

        public ProfileSnapshot Capture()
        {
            var sources = new string[collected.Count];
            collected.CopyTo(sources);
            Array.Sort(sources, StringComparer.Ordinal);
            var progress = new QuestProgress[quests.Count];
            int index = 0;
            foreach (var quest in quests) progress[index++] = new QuestProgress(quest.Key, quest.Value);
            return new ProfileSnapshot
            {
                schemaVersion = ProfileSnapshot.CurrentVersion, slots = slots.ToArray(),
                collectedSources = sources, quests = progress
            };
        }

        private static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id.Trim() == id;
    }
}
