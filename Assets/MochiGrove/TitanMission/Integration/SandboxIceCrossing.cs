using System;
using MochiGrove.Environment.Integration;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Integration
{
    // The surveyed deck footprint defines the alignment and dimensions of the repeated tiles.
    internal sealed class SandboxIceCrossing : IDisposable
    {
        private readonly EnvironmentWorldHost environment;
        private readonly ThermalSupportTile[] tiles;
        private readonly float titanSolidFraction;

        internal SandboxIceCrossing(EnvironmentWorldHost environment, BoxCollider footprint, ThermalSupportTile prefab,
            int columns, int rows, float titanSolidFraction)
        {
            if (!footprint || !prefab || columns < 1 || rows < 1 || columns > 16 || rows > 32 ||
                !float.IsFinite(titanSolidFraction) || titanSolidFraction <= 0 || titanSolidFraction > 1)
                throw new ArgumentException("Invalid sandbox ice crossing layout.");
            this.environment = environment;
            this.titanSolidFraction = titanSolidFraction;
            tiles = new ThermalSupportTile[columns * rows];
            Vector3 segment = new Vector3(footprint.size.x / columns, footprint.size.y, footprint.size.z / rows);
            try
            {
                for (int row = 0; row < rows; row++)
                for (int column = 0; column < columns; column++)
                {
                    Vector3 center = footprint.center - footprint.size * .5f +
                        Vector3.Scale(segment, new Vector3(column + .5f, .5f, row + .5f));
                    var tile = Object.Instantiate(prefab, footprint.transform.TransformPoint(center),
                        footprint.transform.rotation, environment.transform);
                    tiles[row * columns + column] = tile;
                    tile.transform.localScale = Vector3.Scale(segment, footprint.transform.lossyScale);
                    tile.Bind(environment, Guid.NewGuid());
                }
            }
            catch { Dispose(); throw; }
        }

        internal bool Step()
        {
            bool changed = false;
            foreach (var tile in tiles)
            {
                bool light = tile.SupportsLoad(0);
                bool heavy = tile.SupportsLoad(titanSolidFraction);
                tile.ReadPhase(environment);
                changed |= light != tile.SupportsLoad(0) || heavy != tile.SupportsLoad(titanSolidFraction);
            }
            return changed;
        }

        internal bool Supports(Vector3 point, bool titan)
        {
            foreach (var tile in tiles) if (tile.Supports(point, titan ? titanSolidFraction : 0)) return true;
            return false;
        }

        internal bool TrySurface(Vector3 point, out RaycastHit hit)
        {
            foreach (var tile in tiles) if (tile.TrySurface(point, out hit)) return true;
            hit = default;
            return false;
        }

        public void Dispose()
        {
            foreach (var tile in tiles)
                if (tile)
                {
                    tile.gameObject.SetActive(false);
                    Object.Destroy(tile.gameObject);
                }
        }
    }
}
