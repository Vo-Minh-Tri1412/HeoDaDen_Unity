using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    public readonly struct TerrainMaterialRegion
    {
        public Rect WorldXZ { get; }
        public ThermalMixture Material { get; }
        public TerrainMaterialRegion(Rect worldXZ, ThermalMixture material) { WorldXZ = worldXZ; Material = material; }
        public bool Contains(Vector3 position) => WorldXZ.Contains(new Vector2(position.x, position.z));
    }
}
