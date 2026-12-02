using System;

namespace MochiGrove.Inventory
{
    /// <summary>Inventory-relevant facts about an item type. Content assets adapt to this through <see cref="IItemCatalog"/>.</summary>
    public readonly struct ItemSpec
    {
        public string Id { get; }
        public int Width { get; }
        public int Height { get; }
        public int StackLimit { get; }
        /// <summary>Mass of one unit in kilograms.</summary>
        public float Mass { get; }
        public int Area => Width * Height;

        public ItemSpec(string id, int width, int height, int stackLimit, float mass)
        {
            if (string.IsNullOrWhiteSpace(id) || width < 1 || height < 1 || width > 16 || height > 16 || stackLimit < 1 ||
                !float.IsFinite(mass) || mass < 0)
                throw new ArgumentException("Invalid inventory item spec: " + id);
            Id = id; Width = width; Height = height; StackLimit = stackLimit; Mass = mass;
        }

        public int WidthWhen(bool rotated) => rotated ? Height : Width;
        public int HeightWhen(bool rotated) => rotated ? Width : Height;
    }

    public interface IItemCatalog
    {
        bool TryGetSpec(string itemId, out ItemSpec spec);
    }
}
