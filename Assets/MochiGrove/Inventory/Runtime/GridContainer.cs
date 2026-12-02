using System;
using System.Collections.Generic;

namespace MochiGrove.Inventory
{
    /// <summary>
    /// A 2D grid of cells (body pockets, backpack, saddlebag, ground pile...). Items occupy a rectangle and may be
    /// rotated. The grid only answers geometry questions; every mutation goes through <see cref="InventoryLedger"/>.
    /// </summary>
    public sealed class GridContainer
    {
        private readonly List<ItemEntry> entries = new();
        private readonly ItemEntry[] cells;
        public string Id { get; }
        /// <summary>Content-defined category such as "body", "backpack", "saddlebag" or "pile". Used by access rules.</summary>
        public string Kind { get; }
        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<ItemEntry> Entries => entries;
        public bool IsEmpty => entries.Count == 0;

        internal GridContainer(string id, string kind, int width, int height)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(kind) || width < 1 || height < 1 || width > 32 || height > 32)
                throw new ArgumentException("Invalid container definition: " + id);
            Id = id; Kind = kind; Width = width; Height = height;
            cells = new ItemEntry[width * height];
        }

        public ItemEntry At(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height ? cells[y * Width + x] : null;

        public bool Fits(in ItemSpec spec, int x, int y, bool rotated, ItemEntry ignore = null)
        {
            int w = spec.WidthWhen(rotated), h = spec.HeightWhen(rotated);
            if (x < 0 || y < 0 || x + w > Width || y + h > Height) return false;
            for (int cy = y; cy < y + h; cy++)
            for (int cx = x; cx < x + w; cx++)
            {
                var occupant = cells[cy * Width + cx];
                if (occupant != null && occupant != ignore) return false;
            }
            return true;
        }

        /// <summary>First free rectangle scanning rows, trying the unrotated shape first.</summary>
        public bool TryFindSpace(in ItemSpec spec, out int x, out int y, out bool rotated, ItemEntry ignore = null)
        {
            for (int pass = 0; pass < (spec.Width == spec.Height ? 1 : 2); pass++)
            {
                rotated = pass == 1;
                for (y = 0; y < Height; y++)
                for (x = 0; x < Width; x++)
                    if (Fits(spec, x, y, rotated, ignore)) return true;
            }
            x = y = 0; rotated = false;
            return false;
        }

        public int CountOf(string itemId)
        {
            int total = 0;
            foreach (var entry in entries) if (entry.ItemId == itemId) total += entry.Quantity;
            return total;
        }

        public float Mass(IItemCatalog catalog)
        {
            float mass = 0;
            foreach (var entry in entries)
                if (catalog.TryGetSpec(entry.ItemId, out var spec)) mass += spec.Mass * entry.Quantity;
            return mass;
        }

        internal int IndexOf(ItemEntry entry) => entries.IndexOf(entry);

        internal void Place(ItemEntry entry, in ItemSpec spec, int x, int y, bool rotated, int index = -1)
        {
            if (entry.Container != null || !Fits(spec, x, y, rotated)) throw new InvalidOperationException("Cell range is not free.");
            entry.X = x; entry.Y = y; entry.Rotated = rotated; entry.Container = this;
            Mark(entry, spec, entry);
            entries.Insert(index < 0 ? entries.Count : index, entry);
        }

        internal void Remove(ItemEntry entry, in ItemSpec spec)
        {
            if (entry.Container != this) throw new InvalidOperationException("Entry belongs to another container.");
            Mark(entry, spec, null);
            entries.Remove(entry);
            entry.Container = null;
        }

        private void Mark(ItemEntry entry, in ItemSpec spec, ItemEntry value)
        {
            int w = spec.WidthWhen(entry.Rotated), h = spec.HeightWhen(entry.Rotated);
            for (int cy = entry.Y; cy < entry.Y + h; cy++)
            for (int cx = entry.X; cx < entry.X + w; cx++)
                cells[cy * Width + cx] = value;
        }
    }
}
