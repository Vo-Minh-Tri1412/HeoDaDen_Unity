using System.Collections.Generic;
using MochiGrove.Environment.Integration;
using UnityEngine;

namespace MochiGrove.TitanMission.Editor
{
    /// <summary>Catalog-driven rules for decorating baked Corridor/Timberline/WorldObjects prefabs with LODs and ReactiveMatter.</summary>
    [CreateAssetMenu(menuName = "MochiGrove/The Blue/Vegetation Palette Profile")]
    public sealed class VegetationPaletteProfile : ScriptableObject
    {
        public VegetationPaletteEntry[] entries = System.Array.Empty<VegetationPaletteEntry>();
        public Material[] cardMaterialsToDisable = System.Array.Empty<Material>();
        public Material corridorWoodMaterial;
        public ReactiveMaterialProfile woodProfile;
        public Material corridorRockMaterial;
        public ReactiveMaterialProfile stoneProfile;

        private Dictionary<GameObject, VegetationPaletteEntry> lookup;

        public bool TryFind(GameObject sourcePrefab, out VegetationPaletteEntry entry)
        {
            if (!sourcePrefab)
            {
                entry = null;
                return false;
            }
            if (lookup == null || lookup.Count != (entries?.Length ?? 0))
            {
                lookup = new Dictionary<GameObject, VegetationPaletteEntry>();
                if (entries != null)
                {
                    foreach (var e in entries)
                    {
                        if (e != null && e.sourcePrefab && !lookup.ContainsKey(e.sourcePrefab))
                            lookup.Add(e.sourcePrefab, e);
                    }
                }
            }
            return lookup.TryGetValue(sourcePrefab, out entry);
        }
    }
}
