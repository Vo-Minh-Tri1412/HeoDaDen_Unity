using System;
using System.Collections.Generic;
using MochiGrove.World.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class TitanRouteTerrainLook : MonoBehaviour
    {
        [SerializeField] private WorldStreamer world;
        [SerializeField] private Vector2Int[] cells;
        [SerializeField] private TerrainLayer snow, meadow, rock;
        [SerializeField, Min(1)] private float basemapDistance = 110;
        private readonly Dictionary<WorldCell, (TerrainData source, TerrainData local,
            TerrainLayer[] copies, float originalDistance)> applied = new();

        private void OnEnable()
        {
            if (!world) return;
            world.CellReady += Bind;
            world.CellUnloading += Unbind;
            var ready = new List<WorldCellNotification>();
            world.CopyReadyCells(ready);
            foreach (var cell in ready) Bind(cell);
        }

        private void Bind(WorldCellNotification notice)
        {
            var cell = notice.Cell;
            if (Array.IndexOf(cells, notice.Coordinate) < 0 || applied.ContainsKey(cell)) return;
            var terrain = cell.Terrain;
            var source = terrain.terrainData;
            var local = Instantiate(source);
            local.name = source.name + " (The Blue v004 visual)";
            var layers = source.terrainLayers;
            var clones = new List<TerrainLayer>();
            try
            {
                if (cell.SurfaceIds.Length != layers.Length) throw new InvalidOperationException("Terrain surface ID mismatch.");
                Vector3 origin = terrain.transform.position;
                for (int i = 0; i < layers.Length; i++)
                {
                    var selected = cell.SurfaceIds[i] switch { "Snow" => snow, "Meadow" => meadow, "Rock" => rock, _ => null };
                    if (!selected) continue;
                    var layer = Instantiate(selected);
                    clones.Add(layer);
                    layer.tileOffset += new Vector2(origin.x, origin.z);
                    layers[i] = layer;
                }
                if (clones.Count == 0) { Destroy(local); return; }
                // Keep count, order, weights, holes and height samples from the streamed cell.
                local.terrainLayers = layers;
                float previousDistance = terrain.basemapDistance;
                terrain.terrainData = local;
                cell.Collider.terrainData = local;
                terrain.basemapDistance = basemapDistance;
                applied.Add(cell, (source, local, clones.ToArray(), previousDistance));
            }
            catch
            {
                if (terrain.terrainData == local) terrain.terrainData = source;
                if (cell.Collider.terrainData == local) cell.Collider.terrainData = source;
                foreach (var layer in clones) Destroy(layer);
                Destroy(local);
                throw;
            }
        }

        private void Unbind(WorldCellNotification notice) => Restore(notice.Cell);

        private void Restore(WorldCell cell)
        {
            if (!applied.Remove(cell, out var pair)) return;
            if (cell)
            {
                if (cell.Terrain && cell.Terrain.terrainData == pair.local)
                {
                    cell.Terrain.terrainData = pair.source;
                    cell.Terrain.basemapDistance = pair.originalDistance;
                }
                if (cell.Collider && cell.Collider.terrainData == pair.local) cell.Collider.terrainData = pair.source;
            }
            foreach (var layer in pair.copies) Destroy(layer);
            Destroy(pair.local);
        }

        private void OnDisable()
        {
            if (world)
            {
                world.CellReady -= Bind;
                world.CellUnloading -= Unbind;
            }
            foreach (var cell in new List<WorldCell>(applied.Keys)) Restore(cell);
        }
    }
}
