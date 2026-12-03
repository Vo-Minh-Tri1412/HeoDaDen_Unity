using UnityEngine;

namespace MochiGrove.World.Editor.Ecosystem
{
    /// <summary>Terrain materials and transition tuning shared by the ecosystem bakes.</summary>
    public sealed class EcosystemGroundPalette : ScriptableObject
    {
        public TerrainLayer snow, rock, arid, sand, tundra;
        public TerrainLayer dryGrass, freshGrass, dampGrass, litter, moss, trail;

        [Tooltip("Slope in degrees over which exposed stone replaces soil or snow.")]
        public Vector2 rockSlope = new Vector2(32f, 40f);
        [Min(0)] public float crestExposureDegrees = 7f;
        [Min(0)] public float rockEdgeBreakupDegrees = 5f;
        [Range(0, 1)] public float mossCover = 0.85f;
        [Tooltip("Scale of slow ground colour changes visible beyond grass draw distance.")]
        [Min(8)] public float moisturePatchMetres = 110f;
    }
}
