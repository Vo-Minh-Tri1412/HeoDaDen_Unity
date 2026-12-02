using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Inventory;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    /// <summary>
    /// Mission-side access to the shared inventory ledger: the player's pockets/backpack and the horse's saddlebag.
    /// Access decisions come from where containers physically are (worn, on the horse, on the ground).
    /// </summary>
    internal sealed class ExpeditionSupplies
    {
        internal const string HorseHolder = "horse";
        internal const string SaddlebagId = "horse.saddlebag";
        private readonly FoundationProgress progress;
        private readonly ExpeditionRules rules;
        internal PlayerInventory Bag => progress.Bag;
        internal InventoryLedger Ledger => progress.Bag.Ledger;
        internal GridContainer Saddlebag => Ledger.Get(SaddlebagId);

        internal ExpeditionSupplies(FoundationProgress progress, ExpeditionRules rules, ExpeditionTuning profile, Vector2Int saddlebagGrid)
        {
            this.progress = progress;
            this.rules = rules;
            if (!Ledger.TryGet(SaddlebagId, out _))
                Ledger.Create(SaddlebagId, InventoryKinds.Saddlebag, Mathf.Max(1, saddlebagGrid.x), Mathf.Max(1, saddlebagGrid.y),
                    ContainerLocation.HeldBy(HorseHolder));
            foreach (var spawn in profile.wildlife)
                foreach (var row in spawn.species.loot)
                    if (!progress.Items.ContainsKey(row.id)) throw new InvalidOperationException("Loot table item not in the mission catalog " + row.id);
        }

        /// <summary>The personal inventory panel needs the backpack on the player's back.</summary>
        internal bool PersonalAccess => Bag.WearingBackpack;
        internal bool BackpackOnHorse => Bag.Backpack != null && Ledger.LocationOf(Bag.Backpack).IsHeldBy(HorseHolder);
        internal int Count(string id) => progress.Count(id);

        /// <summary>Loot goes into pockets/backpack; whatever does not fit stays on the corpse.</summary>
        internal bool Pickup(WildlifeRecord animal) => rules.TransferLoot(animal, rows =>
            Ledger.TryExchange(Array.Empty<(string, int)>(), rows.Select(row => (row.id, row.quantity)).ToArray(), Bag.Personal()));

        /// <summary>One-key use (hotbar, radial wheel): body pockets only.</summary>
        internal bool UseQuick(FoundationItem item, FoundationVitals vitals) => Use(item, vitals, Bag.Quick());

        /// <summary>Use from the inventory panel: anything carried.</summary>
        internal bool UsePersonal(FoundationItem item, FoundationVitals vitals) => Use(item, vitals, Bag.Personal());

        private bool Use(FoundationItem item, FoundationVitals vitals, IReadOnlyList<GridContainer> scope)
        {
            if (!Ledger.TryConsume(item.Id, 1, scope)) return false;
            vitals.Consume(item, progress.Stats);
            return true;
        }

        /// <summary>Moves one carried stack into the saddlebag (backpack contents first, then pockets).</summary>
        internal bool StoreOnHorse()
        {
            foreach (var container in Bag.Personal())
                foreach (var entry in container.Entries.ToArray())
                    if (Ledger.TryMoveAuto(entry, entry.Quantity, new[] { Saddlebag })) return true;
            return false;
        }

        internal bool TakeFromHorse()
        {
            foreach (var entry in Saddlebag.Entries.ToArray())
                if (Ledger.TryMoveAuto(entry, entry.Quantity, Bag.Personal())) return true;
            return false;
        }

        /// <summary>Where an item with this id currently is, by its container's location (null when not in any container).</summary>
        internal ContainerLocation? LocationOf(string itemId)
        {
            foreach (var container in Ledger.Containers)
                if (container.CountOf(itemId) > 0) return Ledger.LocationOf(container);
            return null;
        }

        internal int CountEverywhere(string itemId) => Ledger.Count(itemId, Ledger.Containers.ToArray());
    }
}
