using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.World.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/World/Cell Catalog")]
    public sealed class WorldCellCatalog : ScriptableObject
    {
        [SerializeField] private IslandDefinition definition;
        [SerializeField] private List<WorldCellEntry> cells = new List<WorldCellEntry>();

        public IslandDefinition Definition => definition;
        public IReadOnlyList<WorldCellEntry> Cells => cells;

        public void Configure(IslandDefinition island, List<WorldCellEntry> entries)
        {
            definition = island;
            cells = new List<WorldCellEntry>(entries);
        }

        public void Validate()
        {
            if (definition == null) throw new InvalidOperationException("Island definition is missing.");
            definition.Validate();
            if (cells.Count != definition.CellsPerAxis * definition.CellsPerAxis)
                throw new InvalidOperationException("Runtime catalog must contain every cell, including ocean cells.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var coordinates = new HashSet<Vector2Int>();
            foreach (var cell in cells)
            {
                if (cell == null || string.IsNullOrWhiteSpace(cell.Id) || !ids.Add(cell.Id) ||
                    !coordinates.Add(cell.Coordinate) || cell.Scene == null || !cell.Scene.RuntimeKeyIsValid())
                    throw new InvalidOperationException("Cell ID, coordinate or scene reference is invalid.");
                if ((cell.Bounds.center - definition.CellBounds(cell.Coordinate).center).sqrMagnitude > 0.01f)
                    throw new InvalidOperationException("Cell bounds disagree with the island grid: " + cell.Id);
            }
        }
    }
}
