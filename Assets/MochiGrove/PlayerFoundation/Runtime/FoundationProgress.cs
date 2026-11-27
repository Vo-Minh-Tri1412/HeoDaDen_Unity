using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.PlayerFoundation.Contracts;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    public sealed class FoundationProgress
    {
        private readonly FoundationCatalog catalog;
        private readonly float baseAttack, baseWalkSpeed;
        private readonly Dictionary<string, FoundationItem> items = new Dictionary<string, FoundationItem>(StringComparer.Ordinal);
        private readonly Dictionary<string, FoundationSpell> spells = new Dictionary<string, FoundationSpell>(StringComparer.Ordinal);
        private Dictionary<string, int> inventory = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<EquipmentSlot, string> equipment = new Dictionary<EquipmentSlot, string>();
        private readonly HashSet<string> unlocked = new HashSet<string>(StringComparer.Ordinal);
        private readonly FoundationBinding[] hotbar = new FoundationBinding[8];
        public IReadOnlyDictionary<string, FoundationItem> Items => items;
        public IReadOnlyDictionary<string, FoundationSpell> Spells => spells;
        public IEnumerable<KeyValuePair<string, int>> Inventory => inventory;
        public string ActiveSpell { get; private set; }
        public int SelectedSlot { get; private set; } = 1;
        public PlayerStats Stats => ResolveStats(EquipmentSlot.None, null);

        public FoundationProgress(FoundationCatalog catalog, FoundationSnapshot saved = null,
            float baseAttack = 0, float baseWalkSpeed = 1)
        {
            this.catalog = catalog;
            if (!PositiveOrZero(baseAttack) || !float.IsFinite(baseWalkSpeed) || baseWalkSpeed <= 0)
                throw new ArgumentOutOfRangeException(nameof(baseWalkSpeed), "Invalid base player stats.");
            this.baseAttack = baseAttack;
            this.baseWalkSpeed = baseWalkSpeed;
            catalog.ValidateTiming();
            foreach (var item in catalog.Items)
            {
                if (!item || string.IsNullOrWhiteSpace(item.Id) || item.StackLimit < 1 ||
                    !Enum.IsDefined(typeof(ItemKind), item.Kind) || !Enum.IsDefined(typeof(EquipmentSlot), item.Slot) ||
                    (item.Kind == ItemKind.Equipment) != (item.Slot != EquipmentSlot.None) ||
                    !ValidStats(item.Modifiers) || !PositiveOrZero(item.Health) || !PositiveOrZero(item.Hunger) ||
                    !PositiveOrZero(item.Thirst) || !PositiveOrZero(item.Warmth) || !items.TryAdd(item.Id, item))
                    throw new InvalidOperationException("Invalid or duplicate Foundation item.");
            }
            foreach (var spell in catalog.Spells)
            {
                if (!spell || string.IsNullOrWhiteSpace(spell.Id) || spell.UnlockCost < 0 ||
                    (spell.IsUtility ? spell.Ability || !PositiveOrZero(spell.UtilityMana) || !PositiveOrZero(spell.UtilityCooldownSeconds) :
                        !spell.Ability || spell.Id != spell.Ability.Snapshot().Id) ||
                    !spells.TryAdd(spell.Id, spell))
                    throw new InvalidOperationException("Invalid or duplicate Foundation spell.");
                if (spell.UnlockCost == 0 && string.IsNullOrEmpty(spell.PrerequisiteId))
                {
                    unlocked.Add(spell.Id);
                    if (!spell.IsUtility) ActiveSpell ??= spell.Id;
                }
            }
            foreach (var spell in spells.Values)
            {
                if (spell.UnlockCost > 0 && !items.ContainsKey(catalog.InsightItemId))
                    throw new InvalidOperationException("Unlock currency missing from catalog.");
                var seen = new HashSet<string>(StringComparer.Ordinal) { spell.Id };
                var prerequisite = spell.PrerequisiteId;
                while (!string.IsNullOrEmpty(prerequisite))
                {
                    if (!spells.TryGetValue(prerequisite, out var required) || !seen.Add(prerequisite))
                        throw new InvalidOperationException("Missing or circular spell prerequisite.");
                    prerequisite = required.PrerequisiteId;
                }
            }
            if (ActiveSpell == null) throw new InvalidOperationException("Catalog requires an initially unlocked spell.");
            if (saved == null)
            {
                LoadInventory(catalog.StarterInventory);
                LoadBindings(catalog.StarterHotbar);
            }
            else Load(saved);
        }

        public int Count(string id) => id != null && inventory.TryGetValue(id, out var count) ? count : 0;
        public bool Unlocked(string id) => id != null && unlocked.Contains(id);
        public string Equipped(EquipmentSlot slot) => equipment.TryGetValue(slot, out var item) ? item : null;
        public FoundationBinding Binding(int slot) => hotbar[slot - 1];

        public bool Consume(string id)
        {
            int quantity = Count(id);
            if (quantity == 0) return false;
            SetCount(inventory, id, quantity - 1);
            return true;
        }

        public PlayerCommandResult TryExchange(IReadOnlyList<FoundationStack> outgoing, IReadOnlyList<FoundationStack> incoming)
        {
            if (outgoing == null || incoming == null) return PlayerCommandResult.Invalid;
            var proposed = new Dictionary<string, int>(inventory, StringComparer.Ordinal);
            foreach (var stack in outgoing)
            {
                if (!ValidExchangeStack(stack)) return PlayerCommandResult.Invalid;
                proposed.TryGetValue(stack.id, out int count);
                if (count < stack.quantity) return PlayerCommandResult.Missing;
                SetCount(proposed, stack.id, count - stack.quantity);
            }
            foreach (var stack in incoming)
            {
                if (!ValidExchangeStack(stack)) return PlayerCommandResult.Invalid;
                proposed.TryGetValue(stack.id, out int count);
                if (count > int.MaxValue - stack.quantity) return PlayerCommandResult.Full;
                SetCount(proposed, stack.id, count + stack.quantity);
            }
            if (!Fits(proposed)) return PlayerCommandResult.Full;
            inventory = proposed;
            return PlayerCommandResult.Ok;
        }

        private bool ValidExchangeStack(FoundationStack stack) =>
            !string.IsNullOrEmpty(stack.id) && stack.quantity > 0 && items.ContainsKey(stack.id);

        public PlayerCommandResult Equip(string id)
        {
            if (id == null || !items.TryGetValue(id, out var item) || item.Kind != ItemKind.Equipment)
                return PlayerCommandResult.Invalid;
            if (Count(id) <= 0) return PlayerCommandResult.Missing;
            string old = Equipped(item.Slot);
            if (id == old) return PlayerCommandResult.Ok;
            var proposed = new Dictionary<string, int>(inventory, StringComparer.Ordinal);
            SetCount(proposed, id, Count(id) - 1);
            if (old != null)
            {
                if (Count(old) == int.MaxValue) return PlayerCommandResult.Full;
                SetCount(proposed, old, Count(old) + 1);
            }
            if (!Fits(proposed)) return PlayerCommandResult.Full;
            inventory = proposed;
            equipment[item.Slot] = id;
            return PlayerCommandResult.Ok;
        }

        public PlayerCommandResult Unequip(EquipmentSlot slot)
        {
            string id = Equipped(slot);
            if (id == null) return PlayerCommandResult.Missing;
            var proposed = new Dictionary<string, int>(inventory, StringComparer.Ordinal);
            if (Count(id) == int.MaxValue) return PlayerCommandResult.Full;
            SetCount(proposed, id, Count(id) + 1);
            if (!Fits(proposed)) return PlayerCommandResult.Full;
            inventory = proposed;
            equipment.Remove(slot);
            return PlayerCommandResult.Ok;
        }

        public PlayerStats Preview(string id)
        {
            return id != null && items.TryGetValue(id, out var item) && item.Kind == ItemKind.Equipment
                ? ResolveStats(item.Slot, id) : Stats;
        }

        public PlayerCommandResult Unlock(string id)
        {
            if (id == null || !spells.TryGetValue(id, out var spell)) return PlayerCommandResult.Invalid;
            if (Unlocked(id)) return PlayerCommandResult.Ok;
            if (!string.IsNullOrEmpty(spell.PrerequisiteId) && !Unlocked(spell.PrerequisiteId))
                return PlayerCommandResult.Locked;
            if (Count(catalog.InsightItemId) < spell.UnlockCost) return PlayerCommandResult.Missing;
            if (spell.UnlockCost > 0)
                SetCount(inventory, catalog.InsightItemId, Count(catalog.InsightItemId) - spell.UnlockCost);
            unlocked.Add(id);
            return PlayerCommandResult.Ok;
        }

        public PlayerCommandResult Assign(int slot, HotbarKind kind, string id)
        {
            if (!ValidSlot(slot)) return PlayerCommandResult.Invalid;
            if (kind == HotbarKind.Item && Count(id) == 0) return PlayerCommandResult.Missing;
            if (kind == HotbarKind.Spell && spells.ContainsKey(id ?? "") && !Unlocked(id)) return PlayerCommandResult.Locked;
            var binding = new FoundationBinding(kind, kind == HotbarKind.Empty ? null : id);
            if (!ValidBinding(binding)) return PlayerCommandResult.Invalid;
            hotbar[slot - 1] = binding;
            return PlayerCommandResult.Ok;
        }

        public void SelectSlot(int slot)
        {
            if (!ValidSlot(slot)) throw new ArgumentOutOfRangeException(nameof(slot));
            SelectedSlot = slot;
            var binding = hotbar[slot - 1];
            if (binding.kind == HotbarKind.Spell && Unlocked(binding.id) && !spells[binding.id].IsUtility) ActiveSpell = binding.id;
        }

        public void CaptureInto(FoundationSnapshot snapshot)
        {
            snapshot.inventory = inventory.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => new FoundationStack(x.Key, x.Value)).ToArray();
            snapshot.equipment = equipment.OrderBy(x => x.Key).Select(x => new FoundationGear(x.Key, x.Value)).ToArray();
            snapshot.unlocked = unlocked.OrderBy(x => x, StringComparer.Ordinal).ToArray();
            snapshot.hotbar = (FoundationBinding[])hotbar.Clone();
            snapshot.activeSpell = ActiveSpell;
            snapshot.selectedHotbar = SelectedSlot;
        }

        private void Load(FoundationSnapshot saved)
        {
            if (!FoundationSaveStore.ShapeValid(saved) || !ValidSlot(saved.selectedHotbar))
                throw new InvalidDataException("Unsupported Foundation save.");
            LoadInventory(saved.inventory);
            foreach (var gear in saved.equipment)
                if (string.IsNullOrWhiteSpace(gear.id) || !items.TryGetValue(gear.id, out var item) ||
                    item.Kind != ItemKind.Equipment || gear.slot != item.Slot || !equipment.TryAdd(gear.slot, gear.id))
                    throw new InvalidDataException("Unknown, invalid, or duplicate equipment in save.");
            unlocked.Clear();
            foreach (string id in saved.unlocked)
                if (string.IsNullOrWhiteSpace(id) || !spells.ContainsKey(id) || !unlocked.Add(id))
                    throw new InvalidDataException("Unknown or duplicate spell in save.");
            foreach (string id in unlocked)
            {
                string prerequisite = spells[id].PrerequisiteId;
                if (!string.IsNullOrEmpty(prerequisite) && !Unlocked(prerequisite))
                    throw new InvalidDataException("Unlocked spell requires an unlocked prerequisite.");
            }
            if (!Unlocked(saved.activeSpell) || spells[saved.activeSpell].IsUtility)
                throw new InvalidDataException("Saved projectile spell is invalid or locked.");
            ActiveSpell = saved.activeSpell;
            SelectedSlot = saved.selectedHotbar;
            LoadBindings(saved.hotbar);
        }

        private void LoadInventory(FoundationStack[] stacks)
        {
            if (stacks == null) throw new InvalidDataException("Inventory missing.");
            foreach (var stack in stacks)
                if (string.IsNullOrWhiteSpace(stack.id) || stack.quantity < 1 ||
                    !items.ContainsKey(stack.id) || !inventory.TryAdd(stack.id, stack.quantity))
                    throw new InvalidDataException("Unknown, invalid, or duplicate saved item.");
            if (!Fits(inventory)) throw new InvalidDataException("Inventory exceeds configured capacity.");
        }

        private void LoadBindings(FoundationBinding[] bindings)
        {
            if (bindings == null || bindings.Length != hotbar.Length) throw new InvalidDataException("Expected eight hotbar slots.");
            for (int i = 0; i < hotbar.Length; ++i)
            {
                if (!ValidBinding(bindings[i])) throw new InvalidDataException("Invalid hotbar target.");
                hotbar[i] = bindings[i];
            }
        }

        private bool ValidBinding(FoundationBinding value)
        {
            return value.kind switch
            {
                HotbarKind.Empty => string.IsNullOrEmpty(value.id),
                HotbarKind.Item => value.id != null && items.TryGetValue(value.id, out var item) &&
                    (item.Kind == ItemKind.Food || item.Kind == ItemKind.Drink),
                HotbarKind.Spell => Unlocked(value.id),
                _ => false
            };
        }

        private static bool ValidSlot(int slot) => slot >= 1 && slot <= 8;

        private bool Fits(Dictionary<string, int> bag)
        {
            long slots = 0;
            foreach (var stack in bag) slots += ((long)stack.Value + items[stack.Key].StackLimit - 1) / items[stack.Key].StackLimit;
            return slots <= catalog.Capacity;
        }

        private static void SetCount(Dictionary<string, int> bag, string id, int count)
        {
            if (count == 0) bag.Remove(id);
            else bag[id] = count;
        }

        // Equipment is the sole modifier source. Preview and commit ask the same calculator.
        private PlayerStats ResolveStats(EquipmentSlot replacement, string replacementId)
        {
            float attack = baseAttack, defense = 0, health = catalog.MaxHealth, mana = catalog.MaxMana, speed = baseWalkSpeed;
            foreach (var gear in equipment)
            {
                if (gear.Key == replacement) continue;
                Add(items[gear.Value].Modifiers);
            }
            if (replacementId != null) Add(items[replacementId].Modifiers);
            return new PlayerStats(attack, defense, health, mana, speed);

            void Add(PlayerStats value)
            {
                attack += value.Attack;
                defense += value.Defense;
                health += value.MaxHealth;
                mana += value.MaxMana;
                speed += value.MoveSpeed;
            }
        }

        private static bool ValidStats(PlayerStats stats) => PositiveOrZero(stats.Attack) && PositiveOrZero(stats.Defense) &&
            PositiveOrZero(stats.MaxHealth) && PositiveOrZero(stats.MaxMana) && PositiveOrZero(stats.MoveSpeed);
        private static bool PositiveOrZero(float value) => float.IsFinite(value) && value >= 0;
    }
}
