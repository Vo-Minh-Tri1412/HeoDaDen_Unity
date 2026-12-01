using UnityEngine;

namespace MochiGrove.World.Runtime.BiomeCover
{
    // The host prefab is owned by the existing Addressables terrain cell lease.
    public sealed class BiomeTerrainBinding : MonoBehaviour
    {
        [SerializeField] private TerrainData presentation;
        private WorldCell cell;
        private TerrainData original;
        private float originalTreeDistance, originalDetailDistance;
        private int originalFullTreeCount;

        public void Configure(TerrainData data) => presentation = data;

        private void OnEnable()
        {
            if (!Application.isPlaying || !presentation) return;
            cell = GetComponentInParent<WorldCell>();
            if (!cell)
            {
                Debug.LogError("Biome art requires its streamed terrain parent.", this);
                return;
            }

            var terrain = cell.Terrain;
            original = terrain.terrainData;
            originalTreeDistance = terrain.treeDistance;
            originalDetailDistance = terrain.detailObjectDistance;
            originalFullTreeCount = terrain.treeMaximumFullLODCount;
            terrain.terrainData = presentation;
            cell.Collider.terrainData = presentation;
            terrain.treeDistance = 650;
            terrain.detailObjectDistance = 38;
            terrain.treeMaximumFullLODCount = 80;
            terrain.Flush();
        }

        private void OnDisable()
        {
            if (!cell || !original || cell.Terrain.terrainData != presentation)
                return;
            var terrain = cell.Terrain;
            terrain.terrainData = original;
            cell.Collider.terrainData = original;
            terrain.treeDistance = originalTreeDistance;
            terrain.detailObjectDistance = originalDetailDistance;
            terrain.treeMaximumFullLODCount = originalFullTreeCount;
            terrain.Flush();
            original = null;
            cell = null;
        }
    }
}