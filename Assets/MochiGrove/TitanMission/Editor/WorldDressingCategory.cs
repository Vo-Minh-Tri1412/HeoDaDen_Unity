using System;
using UnityEngine;

namespace MochiGrove.TitanMission.Editor
{
    /// <summary>Configurable placement category (trees, rocks, flora) used by WorldDressingProfile.</summary>
    [Serializable]
    public sealed class WorldDressingCategory
    {
        public string label;
        public string[] prefabNames = Array.Empty<string>();
        [Min(0.1f)] public float minScale = 0.85f;
        [Min(0.1f)] public float maxScale = 1.25f;
        [Min(0.2f)] public float clearance = 2.0f;
        [Min(0.5f)] public float occupiedRadius = 1.8f;
        [Min(0f)] public float weight = 1f;
        public string rootPrefabName;
        [Range(0f, 1f)] public float rootChance;
        public float minScaleForRoots = 1.05f;
        public bool allowInSnow = true;
        public bool allowInBarren = true;
        public bool requireSnow;
        [Range(0f, 0.99f)] public float minSlopeCosine;
        public string[] companionPrefabs = Array.Empty<string>();
        [Min(0)] public int minCompanions;
        [Min(0)] public int maxCompanions;
    }
}
