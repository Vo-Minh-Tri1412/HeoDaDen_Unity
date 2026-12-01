using UnityEngine;

namespace MochiGrove.World.Runtime
{
    public readonly struct WorldCellNotification
    {
        public WorldCell Cell { get; }
        public Vector2Int Coordinate { get; }
        public int Generation { get; }
        internal WorldCellNotification(WorldCell cell, int generation)
        { Cell = cell; Coordinate = cell.Coordinate; Generation = generation; }
    }
}
