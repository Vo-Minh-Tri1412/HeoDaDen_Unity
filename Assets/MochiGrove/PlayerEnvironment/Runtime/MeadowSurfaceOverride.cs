using System;
using System.Collections.Generic;
using MochiGrove.World.Runtime;
using UnityEngine;

namespace MochiGrove.PlayerEnvironment.Runtime
{
    [DisallowMultipleComponent]
    public sealed class MeadowSurfaceOverride : MonoBehaviour
    {
        [SerializeField] private WorldStreamer streamer;
        [SerializeField] private MeadowSurfacePreset preset;

        private WorldCell boundCell;
        private TerrainData originalData;
        private TerrainData previewData;
        private float originalBasemapDistance;

        private void OnEnable()
        {
            if (!Application.isPlaying)
                return;
            if (streamer == null || preset == null)
            {
                Debug.LogError("Meadow surface override requires a streamer and preset.", this);
                enabled = false;
                return;
            }

            streamer.CellReady += Apply;
            streamer.CellUnloading += Restore;
            try
            {
                var readyCells = new List<WorldCellNotification>();
                streamer.CopyReadyCells(readyCells);
                foreach (var notice in readyCells)
                    Apply(notice);
            }
            catch
            {
                enabled = false;
                throw;
            }
        }

        private void OnDisable()
        {
            if (streamer != null)
            {
                streamer.CellReady -= Apply;
                streamer.CellUnloading -= Restore;
            }
            Restore();
        }

        private void Apply(WorldCellNotification notice)
        {
            if (notice.Coordinate != preset.Cell || notice.Cell == boundCell)
                return;
            if (boundCell != null)
                throw new InvalidOperationException("Meadow can apply to only one ready cell.");

            var cell = notice.Cell;
            if (!cell.CollisionReady)
                throw new InvalidOperationException("Meadow requires matching terrain and collision data.");

            var source = cell.Terrain.terrainData;
            float sourceBasemapDistance = cell.Terrain.basemapDistance;
            var instance = Instantiate(source);
            instance.name = source.name + " (Meadow surface)";
            instance.hideFlags = HideFlags.DontSave;
            try
            {
                var sourceMaps = source.alphamapTextures;
                foreach (var map in instance.alphamapTextures)
                {
                    if (Array.IndexOf(sourceMaps, map) >= 0)
                        throw new InvalidOperationException("Meadow override requires independent alphamap textures.");
                }

                preset.Apply(instance, cell.SurfaceIds, cell.Terrain.transform.position);
                cell.Terrain.terrainData = instance;
                cell.Collider.terrainData = instance;
                cell.Terrain.basemapDistance = preset.BasemapDistance;
                originalBasemapDistance = sourceBasemapDistance;
                boundCell = cell;
                originalData = source;
                previewData = instance;
            }
            catch
            {
                if (cell.Terrain.terrainData == instance)
                {
                    cell.Terrain.terrainData = source;
                    cell.Terrain.basemapDistance = sourceBasemapDistance;
                }
                if (cell.Collider.terrainData == instance)
                    cell.Collider.terrainData = source;
                Destroy(instance);
                throw;
            }
        }

        private void Restore(WorldCellNotification notice)
        {
            if (notice.Cell == boundCell)
                Restore();
        }

        private void Restore()
        {
            if (boundCell != null)
            {
                if (boundCell.Terrain != null && boundCell.Terrain.terrainData == previewData)
                {
                    boundCell.Terrain.terrainData = originalData;
                    boundCell.Terrain.basemapDistance = originalBasemapDistance;
                }
                if (boundCell.Collider != null && boundCell.Collider.terrainData == previewData)
                    boundCell.Collider.terrainData = originalData;
            }

            if (previewData != null)
                Destroy(previewData);
            boundCell = null;
            originalData = null;
            previewData = null;
        }
    }
}
