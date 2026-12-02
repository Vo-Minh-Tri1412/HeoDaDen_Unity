using System;

namespace MochiGrove.Inventory
{
    /// <summary>
    /// One placed stack or one stateful item instance inside a container. Only the ledger mutates it.
    /// <see cref="State"/> is an opaque key for items whose physical state lives elsewhere (for example the
    /// world-object id of the Titan egg, whose temperature is owned by the environment simulation). Entries with
    /// state never stack.
    /// </summary>
    public sealed class ItemEntry
    {
        public Guid Id { get; }
        public string ItemId { get; }
        public int Quantity { get; internal set; }
        public string State { get; }
        public int X { get; internal set; }
        public int Y { get; internal set; }
        public bool Rotated { get; internal set; }
        public GridContainer Container { get; internal set; }
        public bool Stackable => State == null;

        internal ItemEntry(Guid id, string itemId, int quantity, string state)
        {
            if (id == Guid.Empty || string.IsNullOrWhiteSpace(itemId) || quantity < 1)
                throw new ArgumentException("Invalid item entry.");
            Id = id; ItemId = itemId; Quantity = quantity; State = string.IsNullOrEmpty(state) ? null : state;
        }
    }
}
