using System.Collections.Generic;
using MochiGrove.World.Runtime.Ecosystem;
using UnityEngine;

namespace MochiGrove.World.Editor.Ecosystem
{
    /// <summary>Which ecosystem profiles are baked into which cells of the v005 island.</summary>
    [CreateAssetMenu(menuName = "MochiGrove/World/Ecosystem World Plan", fileName = "EcosystemWorldPlan")]
    public sealed class EcosystemWorldPlan : ScriptableObject
    {
        [Tooltip("Profiles evaluated in every listed cell; each one is gated by its own biome surfaces.")]
        public List<EcosystemProfile> profiles = new();
        [Tooltip("Cell coordinates to populate. Empty means every cell.")]
        public List<Vector2Int> cells = new();
        public int seed = 20261202;
        [Tooltip("Terrain detail (grass/herb) cell size in metres for the island.")]
        public float detailCellMetres = 1f;
        public float treeDistance = 500f;
        public float detailDistance = 110f;
    }
}
