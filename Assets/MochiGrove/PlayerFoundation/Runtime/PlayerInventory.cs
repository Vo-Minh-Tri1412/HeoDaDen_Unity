using System;
using System.Collections.Generic;
using MochiGrove.Inventory;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    /// <summary>
    /// The player's view of the session inventory ledger. Owns the access rules:
    /// body pockets (2x2) are always reachable; the backpack only while worn; other containers (saddlebags, a
    /// dropped backpack, ground piles) only when within reach. Quick use (hotbar, radial wheel) draws from body
    /// pockets only. All movements still go through the ledger.
    /// </summary>
    public sealed class PlayerInventory
    {
        public const string Holder = "player";
        public const string BodyId = "player.body";
        public const string BackpackId = "player.backpack";
        private readonly List<GridContainer> scratch = new();
        public InventoryLedger Ledger { get; }
        public GridContainer Body => Ledger.Get(BodyId);
        public GridContainer Backpack => Ledger.TryGet(BackpackId, out var pack) ? pack : null;
        public bool WearingBackpack => Backpack is { } pack && Ledger.LocationOf(pack).IsHeldBy(Holder);

        public PlayerInventory(InventoryLedger ledger)
        {
            Ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            if (!ledger.TryGet(BodyId, out _)) throw new InvalidOperationException("The ledger has no player body container.");
        }

        public static InventoryLedger CreateNew(IItemCatalog catalog, Vector2Int bodySize, Vector2Int backpackSize, bool wearBackpack, Vector3 spawn)
        {
            var ledger = new InventoryLedger(catalog);
            ledger.Create(BodyId, InventoryKinds.Body, bodySize.x, bodySize.y, ContainerLocation.HeldBy(Holder));
            ledger.Create(BackpackId, InventoryKinds.Backpack, backpackSize.x, backpackSize.y,
                wearBackpack ? ContainerLocation.HeldBy(Holder) : ContainerLocation.At(spawn));
            return ledger;
        }

        /// <summary>A fresh ledger with the catalog's starter items; anything that does not fit is left on the ground at spawn.</summary>
        public static PlayerInventory Starter(FoundationCatalog catalog, Vector3 spawn)
        {
            var bag = new PlayerInventory(CreateNew(new FoundationItemCatalog(catalog.Items), catalog.BodyGrid, catalog.BackpackGrid, true, spawn));
            foreach (var stack in catalog.StarterInventory ?? Array.Empty<FoundationStack>())
            {
                if (string.IsNullOrWhiteSpace(stack.id) || stack.quantity < 1) continue;
                int stored = bag.Pickup(stack.id, stack.quantity);
                bag.SpillToGround(stack.id, stack.quantity - stored, spawn);
            }
            return bag;
        }

        public static PlayerInventory Restore(FoundationCatalog catalog, InventorySnapshot snapshot, out RestoreReport report)
        {
            var ledger = InventoryLedger.Restore(new FoundationItemCatalog(catalog.Items), snapshot, out report);
            if (!ledger.TryGet(BodyId, out _))
                ledger.Create(BodyId, InventoryKinds.Body, catalog.BodyGrid.x, catalog.BodyGrid.y, ContainerLocation.HeldBy(Holder));
            return new PlayerInventory(ledger);
        }

        /// <summary>Body pockets plus the worn backpack (what the player carries on themself).</summary>
        public IReadOnlyList<GridContainer> Personal()
        {
            var list = new List<GridContainer>(2);
            if (WearingBackpack) list.Add(Backpack);
            list.Add(Body);
            return list;
        }

        /// <summary>One-key use (hotbar, Tab wheel) only reaches the body pockets.</summary>
        public IReadOnlyList<GridContainer> Quick() => new[] { Body };

        /// <summary>Containers lying within reach or carried by a nearby holder the player may open (e.g. a calm horse).</summary>
        public IReadOnlyList<GridContainer> Nearby(Vector3 position, float reach, Func<string, bool> holderReachable = null)
        {
            var list = new List<GridContainer>();
            foreach (var container in Ledger.Containers)
            {
                var location = Ledger.LocationOf(container);
                if (location.IsHeldBy(Holder)) continue;
                bool reachable = location.InWorld
                    ? (location.Position - position).sqrMagnitude <= reach * reach
                    : holderReachable != null && holderReachable(location.Holder);
                if (reachable) list.Add(container);
            }
            return list;
        }

        /// <summary>Everything the player can touch right now: personal first, then nearby.</summary>
        public IReadOnlyList<GridContainer> Reachable(Vector3 position, float reach, Func<string, bool> holderReachable = null)
        {
            var list = new List<GridContainer>(Personal());
            list.AddRange(Nearby(position, reach, holderReachable));
            return list;
        }

        public int Count(string itemId) => Ledger.Count(itemId, Personal());
        public int QuickCount(string itemId) => Ledger.Count(itemId, Quick());

        /// <summary>Picks up into the backpack when worn, otherwise the body pockets. Returns units stored.</summary>
        public int Pickup(string itemId, int quantity, string state = null) => state == null
            ? Ledger.Insert(itemId, quantity, Personal())
            : Ledger.TryInsert(itemId, 1, Personal(), state) ? 1 : 0;

        public bool TryPickupAll(string itemId, int quantity, string state = null) => state == null
            ? Ledger.TryInsert(itemId, quantity, Personal())
            : quantity == 1 && Ledger.TryInsert(itemId, 1, Personal(), state);

        /// <summary>Puts units on the ground: merges into a pile within <paramref name="mergeRadius"/> or opens a new one.</summary>
        public bool Drop(ItemEntry entry, int quantity, Vector3 position, float mergeRadius = 1.5f, int pileWidth = 4, int pileHeight = 4)
        {
            if (entry == null) return false;
            var pile = NearestPile(position, mergeRadius) ?? Ledger.CreatePile(position, pileWidth, pileHeight);
            bool ok = Ledger.TryMoveAuto(entry, quantity, new[] { pile });
            if (!ok) Ledger.PruneEmptyPiles();
            return ok;
        }

        /// <summary>Stores units that did not fit anywhere as a ground pile (never deletes items).</summary>
        public void SpillToGround(string itemId, int quantity, Vector3 position, string state = null)
        {
            var pile = NearestPile(position, 1.5f);
            for (int attempt = 0; quantity > 0 && attempt < 16; attempt++)
            {
                pile ??= Ledger.CreatePile(position + Vector3.right * (.6f * attempt), 4, 4);
                int stored = state == null ? Ledger.Insert(itemId, quantity, new[] { pile })
                    : Ledger.TryInsert(itemId, 1, new[] { pile }, state) ? 1 : 0;
                quantity -= stored;
                pile = null; // a full or unsuitable pile: open a fresh one beside it
            }
        }

        public void WearBackpack() { if (Backpack != null) Ledger.Relocate(Backpack, ContainerLocation.HeldBy(Holder)); }
        public void PutBackpack(Vector3 position) { if (Backpack != null) Ledger.Relocate(Backpack, ContainerLocation.At(position)); }
        public void GiveBackpack(string holder) { if (Backpack != null) Ledger.Relocate(Backpack, ContainerLocation.HeldBy(holder)); }

        public float CarriedMass => Ledger.CarriedMass(Holder);

        private GridContainer NearestPile(Vector3 position, float radius)
        {
            GridContainer best = null;
            float bestDistance = radius * radius;
            foreach (var container in Ledger.Containers)
            {
                if (container.Kind != InventoryKinds.Pile) continue;
                var location = Ledger.LocationOf(container);
                if (!location.InWorld) continue;
                float d = (location.Position - position).sqrMagnitude;
                if (d <= bestDistance) { bestDistance = d; best = container; }
            }
            return best;
        }
    }
}
