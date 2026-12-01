using System;
using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [Serializable]
    public sealed class TerrainMaterialOverride
    {
        [SerializeField] private Rect worldXZ;
        [SerializeField] private EnvironmentalMaterialDefinition material;
        public TerrainMaterialRegion Snapshot()
        {
            if (material == null || !float.IsFinite(worldXZ.xMin) || !float.IsFinite(worldXZ.yMin) ||
                !float.IsFinite(worldXZ.xMax) || !float.IsFinite(worldXZ.yMax) || worldXZ.width <= 0 || worldXZ.height <= 0)
                throw new InvalidOperationException("Physical terrain override needs finite positive world XZ bounds and a material.");
            return new TerrainMaterialRegion(worldXZ, new ThermalMixture(material.Snapshot()));
        }
    }
}
