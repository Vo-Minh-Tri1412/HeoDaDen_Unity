using System;

namespace MochiGrove.World.Editor.BiomeCover
{
    [Serializable]
    internal sealed class BiomeCoverSettings
    {
        public int detailResolution;
        public BiomeTerrainLook[] terrainLook;
    }
}