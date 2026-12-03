using System;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    /// <summary>Per-terrain lookup aligned with the authored tree and detail prototype arrays.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Terrain))]
    public sealed class ReactiveTerrainPrototypeMap : MonoBehaviour
    {
        [SerializeField] private TerrainData terrainData;
        [SerializeField] private ReactiveMaterialMap[] trees = Array.Empty<ReactiveMaterialMap>();
        [SerializeField] private ReactiveMaterialMap[] details = Array.Empty<ReactiveMaterialMap>();

        public void Configure(TerrainData data, ReactiveMaterialMap[] treeMaps, ReactiveMaterialMap[] detailMaps)
        {
            if (!data || treeMaps.Length != data.treePrototypes.Length || detailMaps.Length != data.detailPrototypes.Length)
                throw new ArgumentException("Reactive labels must match the terrain prototype arrays.");
            terrainData = data;
            trees = treeMaps;
            details = detailMaps;
        }

        // Match the prefab as well as the index, so a manually reordered table cannot silently return another label.
        public ReactiveMaterialProfile TreeProfile(int prototypeIndex, GameObject prefab) => Find(trees, prototypeIndex, prefab);
        public ReactiveMaterialProfile DetailProfile(int prototypeIndex, GameObject prefab) => Find(details, prototypeIndex, prefab);

        private ReactiveMaterialProfile Find(ReactiveMaterialMap[] maps, int index, GameObject prefab)
        {
            if (!prefab || terrainData != GetComponent<Terrain>().terrainData || (uint)index >= (uint)maps.Length)
                return null;
            var map = maps[index];
            return map && (map.gameObject == prefab || map.transform.IsChildOf(prefab.transform)) ? map.PrimaryProfile : null;
        }
    }
}
