using System;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace MochiGrove.World.Runtime.EnvironmentCorridor
{
    [Serializable]
    public sealed class CorridorCellArt
    {
        [SerializeField] private Vector2Int coordinate;
        [SerializeField] private AssetReferenceGameObject prefab;

        public Vector2Int Coordinate => coordinate;
        public AssetReferenceGameObject Prefab => prefab;

        public CorridorCellArt(Vector2Int coordinate, string assetGuid)
        {
            this.coordinate = coordinate;
            prefab = new AssetReferenceGameObject(assetGuid);
        }
    }
}