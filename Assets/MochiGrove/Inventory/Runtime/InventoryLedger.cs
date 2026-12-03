using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Inventory
{
    /// <summary>
    /// Single owner of every item container in a session and of every item movement between them.
    /// Callers pass the containers an action may touch (already filtered by the game's access rules), so the
    /// ledger never decides who may reach what. Multi-step operations are all-or-nothing.
    /// </summary>
    public sealed class InventoryLedger
    {
        private readonly IItemCatalog catalog;
        private readonly Dictionary<string, GridContainer> containers = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ContainerLocation> locations = new(StringComparer.Ordinal);
        private readonly Dictionary<Guid, ItemEntry> entries = new();
        private List<Action> undo;
        public event Action Changed;
        public IItemCatalog Catalog => catalog;
        public IEnumerable<GridContainer> Containers => containers.Values;

        public InventoryLedger(IItemCatalog catalog) => this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));

        public GridContainer Create(string id, string kind, int width, int height, ContainerLocation location)
        {
            if (containers.ContainsKey(id ?? "")) throw new InvalidOperationException("Duplicate container: " + id);
            var container = new GridContainer(id, kind, width, height);
            containers.Add(id, container);
            locations[id] = location;
            Changed?.Invoke();
            return container;
        }

        public GridContainer CreatePile(Vector3 position, int width, int height) =>
            Create("pile-" + Guid.NewGuid().ToString("N"), InventoryKinds.Pile, width, height, ContainerLocation.At(position));

        public bool TryGet(string id, out GridContainer container) => containers.TryGetValue(id ?? "", out container);
        public GridContainer Get(string id) => TryGet(id, out var c) ? c : throw new KeyNotFoundException("Unknown container: " + id);
        public ContainerLocation LocationOf(GridContainer container) => locations[container.Id];
        public ItemEntry Find(Guid id) => entries.TryGetValue(id, out var entry) ? entry : null;
        public bool Owns(GridContainer container) => container != null && containers.TryGetValue(container.Id, out var own) && own == container;

        public void Relocate(GridContainer container, ContainerLocation location)
        {
            Require(container);
            locations[container.Id] = location;
            Changed?.Invoke();
        }

        /// <summary>Removes a container. Its items are lost unless empty — callers move them first.</summary>
        public void Destroy(GridContainer container)
        {
            Require(container);
            foreach (var entry in new List<ItemEntry>(container.Entries)) { container.Remove(entry, Spec(entry.ItemId)); entries.Remove(entry.Id); }
            containers.Remove(container.Id);
            locations.Remove(container.Id);
            Changed?.Invoke();
        }

        public void PruneEmptyPiles()
        {
            var empty = new List<GridContainer>();
            foreach (var container in containers.Values)
                if (container.Kind == InventoryKinds.Pile && container.IsEmpty) empty.Add(container);
            foreach (var container in empty) Destroy(container);
        }

        public IEnumerable<GridContainer> HeldBy(string holder)
        {
            foreach (var container in containers.Values)
                if (locations[container.Id].IsHeldBy(holder)) yield return container;
        }

        public float CarriedMass(string holder)
        {
            float mass = 0;
            foreach (var container in HeldBy(holder)) mass += container.Mass(catalog);
            return mass;
        }

        public int Count(string itemId, IReadOnlyList<GridContainer> scope)
        {
            int total = 0;
            foreach (var container in scope) total += container.CountOf(itemId);
            return total;
        }

        public ItemSpec Spec(string itemId) =>
            catalog.TryGetSpec(itemId, out var spec) ? spec : throw new KeyNotFoundException("Item not in catalog: " + itemId);

        // ---------- Mutations ----------

        /// <summary>Inserts as many units as fit; returns the count actually stored.</summary>
        public int Insert(string itemId, int quantity, IReadOnlyList<GridContainer> targets, string state = null) =>
            Transaction(() => InsertUnits(itemId, quantity, targets, state), _ => true);

        /// <summary>Inserts all units or nothing.</summary>
        public bool TryInsert(string itemId, int quantity, IReadOnlyList<GridContainer> targets, string state = null) =>
            Transaction(() => InsertUnits(itemId, quantity, targets, state), stored => stored == quantity) == quantity;

        public bool TryConsume(string itemId, int quantity, IReadOnlyList<GridContainer> scope) =>
            Transaction(() => RemoveUnits(itemId, quantity, scope), removed => removed == quantity) == quantity;

        /// <summary>Atomically removes <paramref name="outgoing"/> and stores <paramref name="incoming"/> (crafting, cooking, trading).</summary>
        public bool TryExchange(IReadOnlyList<(string itemId, int quantity)> outgoing, IReadOnlyList<(string itemId, int quantity)> incoming,
            IReadOnlyList<GridContainer> scope)
        {
            bool ok = true;
            Transaction(() =>
            {
                foreach (var (id, qty) in outgoing) ok &= RemoveUnits(id, qty, scope) == qty;
                if (ok) foreach (var (id, qty) in incoming) ok &= InsertUnits(id, qty, scope, null) == qty;
                return 0;
            }, _ => ok);
            return ok;
        }

        /// <summary>Exchanges units from one exact entry for fungible currency held in the recipient's container.</summary>
        public bool TryExchangeExact(ItemEntry entry, int quantity, GridContainer source, GridContainer recipient,
            string currencyId, int payment)
        {
            if (!Owns(source) || !Owns(recipient) || source == recipient || entry == null ||
                entry.Container != source || Find(entry.Id) != entry || quantity < 1 || quantity > entry.Quantity ||
                (!entry.Stackable && quantity != entry.Quantity) || payment < 1 || string.IsNullOrWhiteSpace(currencyId) ||
                !catalog.TryGetSpec(currencyId, out var currency)) return false;

            var goods = Spec(entry.ItemId);
            var sourceScope = new[] { source };
            var recipientScope = new[] { recipient };
            return Transaction(() =>
            {
                bool wholeEntry = quantity == entry.Quantity;
                TakeFrom(entry, quantity, goods);
                if (RemoveUnits(currencyId, payment, recipientScope, fungibleOnly: true) != payment)
                    return 0;

                if (wholeEntry && (!entry.Stackable || goods.StackLimit == 1))
                {
                    if (!recipient.TryFindSpace(goods, out int x, out int y, out bool rotated)) return 0;
                    PlaceLogged(entry, recipient, goods, x, y, rotated);
                }
                else if (InsertUnits(entry.ItemId, quantity, recipientScope, null) != quantity) return 0;

                return InsertUnits(currency.Id, payment, sourceScope, null) == payment ? 1 : 0;
            }, result => result == 1) == 1;
        }

        /// <summary>Moves (part of) an entry to a cell. Drops onto an equal stack merge up to its limit.</summary>
        public bool TryMove(ItemEntry entry, int quantity, GridContainer target, int x, int y, bool rotated)
        {
            if (entry?.Container == null || !Owns(entry.Container) || !Owns(target) || quantity < 1 || quantity > entry.Quantity) return false;
            var spec = Spec(entry.ItemId);
            bool done = false;
            Transaction(() =>
            {
                var occupant = target.At(x, y);
                if (occupant != null && occupant != entry)
                {
                    if (!entry.Stackable || !occupant.Stackable || occupant.ItemId != entry.ItemId) return 0;
                    int room = spec.StackLimit - occupant.Quantity;
                    if (room < quantity) return 0;
                    SetQuantity(occupant, occupant.Quantity + quantity);
                    TakeFrom(entry, quantity, spec);
                    done = true;
                    return 0;
                }
                if (quantity == entry.Quantity)
                {
                    var from = entry.Container;
                    int ox = entry.X, oy = entry.Y; bool orot = entry.Rotated;
                    from.Remove(entry, spec);
                    Log(() => { entry.Container?.Remove(entry, spec); from.Place(entry, spec, ox, oy, orot); });
                    if (!target.Fits(spec, x, y, rotated)) return 0;
                    PlaceLogged(entry, target, spec, x, y, rotated);
                }
                else
                {
                    if (!entry.Stackable || !target.Fits(spec, x, y, rotated)) return 0;
                    TakeFrom(entry, quantity, spec);
                    PlaceLogged(NewEntry(entry.ItemId, quantity, null), target, spec, x, y, rotated);
                }
                done = true;
                return 0;
            }, _ => done);
            return done;
        }

        /// <summary>Moves (part of) an entry into the first place it fits among <paramref name="targets"/>.</summary>
        public bool TryMoveAuto(ItemEntry entry, int quantity, IReadOnlyList<GridContainer> targets)
        {
            if (entry?.Container == null || !Owns(entry.Container) || quantity < 1 || quantity > entry.Quantity) return false;
            var spec = Spec(entry.ItemId);
            if (!entry.Stackable)
            {
                foreach (var target in targets)
                {
                    if (!Owns(target) || target == entry.Container) continue;
                    if (target.TryFindSpace(spec, out int x, out int y, out bool rotated)) return TryMove(entry, 1, target, x, y, rotated);
                }
                return false;
            }
            bool ok = false;
            Transaction(() =>
            {
                var source = entry.Container;
                var others = new List<GridContainer>();
                foreach (var target in targets) if (target != source) others.Add(target);
                TakeFrom(entry, quantity, spec);
                ok = InsertUnits(spec.Id, quantity, others, null) == quantity;
                return 0;
            }, _ => ok);
            return ok;
        }

        /// <summary>Removes and returns one stateful entry (for example the egg leaving the inventory to be placed in the world).</summary>
        public bool TryTake(ItemEntry entry, int quantity)
        {
            if (entry?.Container == null || !Owns(entry.Container) || Find(entry.Id) != entry ||
                quantity < 1 || quantity > entry.Quantity) return false;
            Transaction(() => { TakeFrom(entry, quantity, Spec(entry.ItemId)); return 0; }, _ => true);
            return true;
        }

        // ---------- Persistence ----------

        public InventorySnapshot Capture()
        {
            var records = new List<ContainerRecord>();
            foreach (var container in containers.Values)
            {
                var items = new EntryRecord[container.Entries.Count];
                for (int i = 0; i < items.Length; i++)
                {
                    var e = container.Entries[i];
                    items[i] = new EntryRecord { instance = e.Id.ToString("N"), itemId = e.ItemId, quantity = e.Quantity, state = e.State,
                        x = e.X, y = e.Y, rotated = e.Rotated };
                }
                records.Add(new ContainerRecord { id = container.Id, kind = container.Kind, width = container.Width,
                    height = container.Height, location = locations[container.Id], entries = items });
            }
            records.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            return new InventorySnapshot { schemaVersion = InventorySnapshot.Version, containers = records.ToArray() };
        }

        /// <summary>
        /// Rebuilds a ledger. Unknown items are dropped and reported instead of failing the whole save; entries whose
        /// cells no longer fit (item resized) are re-placed automatically or reported as displaced.
        /// </summary>
        public static InventoryLedger Restore(IItemCatalog catalog, InventorySnapshot snapshot, out RestoreReport report)
        {
            if (snapshot == null || snapshot.schemaVersion != InventorySnapshot.Version || snapshot.containers == null)
                throw new System.IO.InvalidDataException("Unsupported inventory snapshot.");
            var ledger = new InventoryLedger(catalog);
            report = new RestoreReport();
            foreach (var record in snapshot.containers)
            {
                var container = ledger.Create(record.id, record.kind, record.width, record.height, record.location);
                foreach (var item in record.entries ?? Array.Empty<EntryRecord>())
                {
                    if (!catalog.TryGetSpec(item.itemId, out var spec) || item.quantity < 1)
                    { report.Dropped.Add(item); continue; }
                    var id = Guid.TryParse(item.instance, out var parsed) && parsed != Guid.Empty && !ledger.entries.ContainsKey(parsed)
                        ? parsed : Guid.NewGuid();
                    int quantity = Math.Min(item.quantity, spec.StackLimit);
                    var entry = new ItemEntry(id, item.itemId, quantity, item.state);
                    if (container.Fits(spec, item.x, item.y, item.rotated)) container.Place(entry, spec, item.x, item.y, item.rotated);
                    else if (container.TryFindSpace(spec, out int x, out int y, out bool rotated)) container.Place(entry, spec, x, y, rotated);
                    else { report.Displaced.Add(item); continue; }
                    ledger.entries.Add(id, entry);
                    if (item.quantity > quantity) report.Displaced.Add(new EntryRecord { itemId = item.itemId, quantity = item.quantity - quantity });
                }
            }
            return ledger;
        }

        // ---------- Internals ----------

        private int Transaction(Func<int> body, Func<int, bool> commit)
        {
            if (undo != null) return body(); // nested inside an outer transaction
            undo = new List<Action>();
            int result = 0;
            try
            {
                result = body();
                if (!commit(result)) { Rollback(); return 0; }
            }
            catch { Rollback(); throw; }
            undo = null;
            Changed?.Invoke();
            return result;
        }

        private void Rollback()
        {
            var log = undo;
            undo = null;
            for (int i = log.Count - 1; i >= 0; i--) log[i]();
        }

        private void Log(Action revert) => undo?.Add(revert);

        private int InsertUnits(string itemId, int quantity, IReadOnlyList<GridContainer> targets, string state)
        {
            if (quantity < 1 || targets == null) return 0;
            var spec = Spec(itemId);
            int remaining = quantity;
            if (state == null)
                foreach (var target in targets)
                {
                    if (!Owns(target)) continue;
                    foreach (var entry in target.Entries)
                    {
                        if (remaining == 0) break;
                        if (!entry.Stackable || entry.ItemId != itemId || entry.Quantity >= spec.StackLimit) continue;
                        int moved = Math.Min(remaining, spec.StackLimit - entry.Quantity);
                        SetQuantity(entry, entry.Quantity + moved);
                        remaining -= moved;
                    }
                }
            foreach (var target in targets)
            {
                if (!Owns(target)) continue;
                while (remaining > 0 && target.TryFindSpace(spec, out int x, out int y, out bool rotated))
                {
                    int moved = state == null ? Math.Min(remaining, spec.StackLimit) : 1;
                    PlaceLogged(NewEntry(itemId, moved, state), target, spec, x, y, rotated);
                    remaining -= moved;
                    if (state != null) return quantity - remaining;
                }
            }
            return quantity - remaining;
        }

        private int RemoveUnits(string itemId, int quantity, IReadOnlyList<GridContainer> scope, bool fungibleOnly = false)
        {
            if (quantity < 1 || scope == null) return 0;
            var spec = Spec(itemId);
            int remaining = quantity;
            foreach (var container in scope)
            {
                if (!Owns(container)) continue;
                foreach (var entry in new List<ItemEntry>(container.Entries))
                {
                    if (remaining == 0) break;
                    if (entry.ItemId != itemId || (fungibleOnly && !entry.Stackable)) continue;
                    int taken = Math.Min(remaining, entry.Quantity);
                    TakeFrom(entry, taken, spec);
                    remaining -= taken;
                }
            }
            return quantity - remaining;
        }

        private ItemEntry NewEntry(string itemId, int quantity, string state) => new(Guid.NewGuid(), itemId, quantity, state);

        private void PlaceLogged(ItemEntry entry, GridContainer target, in ItemSpec spec, int x, int y, bool rotated)
        {
            var captured = spec;
            target.Place(entry, spec, x, y, rotated);
            entries[entry.Id] = entry;
            Log(() => { target.Remove(entry, captured); entries.Remove(entry.Id); });
        }

        private void TakeFrom(ItemEntry entry, int quantity, in ItemSpec spec)
        {
            if (quantity < entry.Quantity) { SetQuantity(entry, entry.Quantity - quantity); return; }
            var container = entry.Container;
            int x = entry.X, y = entry.Y; bool rotated = entry.Rotated;
            int index = container.IndexOf(entry);
            var captured = spec;
            container.Remove(entry, spec);
            entries.Remove(entry.Id);
            Log(() => { container.Place(entry, captured, x, y, rotated, index); entries[entry.Id] = entry; });
        }

        private void SetQuantity(ItemEntry entry, int quantity)
        {
            int old = entry.Quantity;
            entry.Quantity = quantity;
            Log(() => entry.Quantity = old);
        }

        private void Require(GridContainer container)
        {
            if (!Owns(container)) throw new InvalidOperationException("Container is not owned by this ledger.");
        }
    }

    public static class InventoryKinds
    {
        public const string Body = "body";
        public const string Backpack = "backpack";
        public const string Saddlebag = "saddlebag";
        public const string Pile = "pile";
    }

    public sealed class RestoreReport
    {
        public List<EntryRecord> Dropped { get; } = new();
        public List<EntryRecord> Displaced { get; } = new();
        public bool Clean => Dropped.Count == 0 && Displaced.Count == 0;
    }
}
