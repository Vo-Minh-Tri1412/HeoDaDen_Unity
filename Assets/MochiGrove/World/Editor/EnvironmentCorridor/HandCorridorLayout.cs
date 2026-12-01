using System;

namespace MochiGrove.World.Editor.EnvironmentCorridor
{
    [Serializable]
    internal sealed class HandCorridorLayout
    {
        public string biome;
        public HandCorridorPlacement[] placements;
        public HandCorridorPlot[] plots;
    }
}
