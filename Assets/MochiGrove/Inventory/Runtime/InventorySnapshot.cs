using System;

namespace MochiGrove.Inventory
{
    [Serializable]
    public sealed class InventorySnapshot
    {
        public const int Version = 1;
        public int schemaVersion;
        public ContainerRecord[] containers;
    }

    [Serializable]
    public struct ContainerRecord
    {
        public string id;
        public string kind;
        public int width;
        public int height;
        public ContainerLocation location;
        public EntryRecord[] entries;
    }

    [Serializable]
    public struct EntryRecord
    {
        public string instance;
        public string itemId;
        public int quantity;
        public string state;
        public int x;
        public int y;
        public bool rotated;
    }
}
