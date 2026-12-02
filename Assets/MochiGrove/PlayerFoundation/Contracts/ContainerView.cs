using System;
using System.Collections.Generic;

namespace MochiGrove.PlayerFoundation.Contracts
{
    /// <summary>One placed item in a grid container, in cell units.</summary>
    public readonly struct InventoryCellView
    {
        public string InstanceId { get; }
        public ItemView Item { get; }
        public int X { get; }
        public int Y { get; }
        public int Width { get; }
        public int Height { get; }
        public bool Rotated { get; }
        public bool Usable { get; }

        public InventoryCellView(string instanceId, ItemView item, int x, int y, int width, int height, bool rotated, bool usable)
        {
            InstanceId = instanceId; Item = item; X = x; Y = y; Width = width; Height = height; Rotated = rotated; Usable = usable;
        }
    }

    /// <summary>A container the player can currently see: body pockets, worn backpack, or something within reach.</summary>
    public readonly struct ContainerView
    {
        public string Id { get; }
        /// <summary>"body", "backpack", "saddlebag", "pile" ...</summary>
        public string Kind { get; }
        public string Title { get; }
        public int Width { get; }
        public int Height { get; }
        /// <summary>Carried by the player (pockets or worn backpack) as opposed to nearby.</summary>
        public bool Personal { get; }
        public IReadOnlyList<InventoryCellView> Cells { get; }

        public ContainerView(string id, string kind, string title, int width, int height, bool personal, IReadOnlyList<InventoryCellView> cells)
        {
            Id = id; Kind = kind; Title = title; Width = width; Height = height; Personal = personal;
            Cells = cells ?? Array.Empty<InventoryCellView>();
        }
    }
}
