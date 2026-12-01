namespace MochiGrove.Rpg.Runtime
{
    public readonly struct GrantItem
    {
        public string SourceId { get; }
        public string ItemId { get; }
        public int Quantity { get; }

        public GrantItem(string sourceId, string itemId, int quantity)
        { SourceId = sourceId; ItemId = itemId; Quantity = quantity; }
    }
}
