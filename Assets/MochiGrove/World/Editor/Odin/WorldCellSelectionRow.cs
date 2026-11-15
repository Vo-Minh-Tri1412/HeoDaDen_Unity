using Sirenix.OdinInspector;
using UnityEngine;

namespace MochiGrove.World.Editor.Odin
{
    public sealed class WorldCellSelectionRow
    {
        [ShowInInspector, TableColumnWidth(45, Resizable = false), LabelText("Chọn")]
        public bool Selected { get; set; }

        [ShowInInspector, ReadOnly, LabelText("Ô")]
        public string Name => TerrainCellBaker.CellName(Coordinate);

        [ShowInInspector, ReadOnly, LabelText("X, Z")]
        public Vector2Int Coordinate { get; }

        [ShowInInspector, ReadOnly, LabelText("Đồng bộ đầu vào")]
        public string Status { get; }

        public WorldCellSelectionRow(Vector2Int coordinate, string status)
        { Coordinate = coordinate; Status = status; }
    }
}
