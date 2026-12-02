using System.Collections.Generic;
using MochiGrove.World.Runtime.Ecosystem;
using UnityEngine;

namespace MochiGrove.World.Editor.Ecosystem
{
    /// <summary>A small, reviewable area of the island populated by one ecosystem profile.</summary>
    [CreateAssetMenu(menuName = "MochiGrove/World/Ecosystem Slice", fileName = "EcosystemSlice")]
    public sealed class EcosystemSlice : ScriptableObject
    {
        public EcosystemProfile profile;
        [Tooltip("Island world coordinates (metres) of the slice centre.")]
        public Vector2 centerXZ = new Vector2(2750, 1000);
        [Tooltip("Side length of the fully populated area.")]
        public float coreSizeMetres = 240;
        [Tooltip("Extra terrain around the core; only margin layers (trees) are placed there.")]
        public float marginMetres = 160;
        public int heightmapResolution = 513;
        public int alphamapResolution = 512;
        [Tooltip("Terrain detail (grass) cell size in metres.")]
        public float detailCellMetres = 0.55f;
        public int seed = 20261202;
        [Tooltip("Small-scale ground undulation added on top of the 4 m source heightfield.")]
        public float microReliefMetres = 0.55f;
        [Tooltip("Trail centre line, relative to the slice centre (metres).")]
        public List<Vector2> trail = new List<Vector2>();
        public float trailWidthMetres = 2.2f;
        [Tooltip("Paint the ground from the v005 source surface masks (as the real island cells are painted) instead of the forest-floor treatment.")]
        public bool groundFromSource;
    }
}
