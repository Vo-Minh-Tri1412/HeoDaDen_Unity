using System;

namespace MochiGrove.World.Editor.EnvironmentCorridor
{
    [Serializable]
    internal sealed class HandCorridorPlot
    {
        public string id;
        public string material;
        public string color;
        public HandCorridorCorner[] corners;
    }
}
