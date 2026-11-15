using System;
using UnityEngine;

namespace MochiGrove.World.Runtime
{
    [Serializable]
    public sealed class TerrainSurfaceDefinition
    {
        [SerializeField] private string id;
        [SerializeField] private TerrainLayer template;

        public string Id => id;
        public TerrainLayer Template => template;

        public TerrainSurfaceDefinition(string surfaceId, TerrainLayer layer)
        {
            id = surfaceId;
            template = layer;
        }
    }
}
