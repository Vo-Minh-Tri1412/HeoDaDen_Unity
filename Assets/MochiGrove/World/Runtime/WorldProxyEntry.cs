using System;
using UnityEngine;

namespace MochiGrove.World.Runtime
{
    [Serializable]
    public sealed class WorldProxyEntry
    {
        [SerializeField] private Vector2Int coordinate;
        [SerializeField] private MeshRenderer renderer;

        public Vector2Int Coordinate => coordinate;
        public MeshRenderer Renderer => renderer;

        public WorldProxyEntry(Vector2Int cell, MeshRenderer meshRenderer)
        {
            coordinate = cell;
            renderer = meshRenderer;
        }
    }
}
