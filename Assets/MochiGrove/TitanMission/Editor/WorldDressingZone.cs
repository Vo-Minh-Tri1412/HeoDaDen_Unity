using System;

namespace MochiGrove.TitanMission.Editor
{
    /// <summary>Playable zone bounds and object budgets for deterministic map dressing.</summary>
    [Serializable]
    public sealed class WorldDressingZone
    {
        public string label;
        public float minX, maxX, minZ, maxZ;
        public int treeCount;
        public int rockCount;
        public int cliffCount;
        public int floraCount;
    }
}
