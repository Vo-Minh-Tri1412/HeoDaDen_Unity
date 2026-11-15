using System;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace MochiGrove.World.Runtime
{
    [Serializable]
    public sealed class WorldCellEntry
    {
        [SerializeField] private string id;
        [SerializeField] private Vector2Int coordinate;
        [SerializeField] private Bounds bounds;
        [SerializeField] private AssetReference scene;

        public string Id => id;
        public Vector2Int Coordinate => coordinate;
        public Bounds Bounds => bounds;
        public AssetReference Scene => scene;

        public WorldCellEntry(string cellId, Vector2Int cell, Bounds cellBounds, string sceneGuid)
        {
            id = cellId;
            coordinate = cell;
            bounds = cellBounds;
            scene = new AssetReference(sceneGuid);
        }
    }
}
