using System;

namespace MochiGrove.World.Editor.EnvironmentCorridor
{
    [Serializable]
    internal sealed class HandCorridorPlacement
    {
        public string asset;
        public string mesh;
        public string material;
        public string group;
        public float station;
        public float across;
        public float height;
        public float breadth;
        public float yaw;
        public float sink;
    }
}
