using System.Collections.Generic;
using UnityEngine;
namespace MochiGrove.PlayerFoundation.Contracts
{
    public interface IPlayerMapSource
    {
        Texture2D Texture { get; }
        Rect WorldXZ { get; }
        Vector2 WorldToUv(Vector3 world);
        Vector3 UvToWorld(Vector2 uv, float y);
        string RegionAt(Vector3 world);
        IReadOnlyList<PlayerMapPoint> Points { get; }
    }
}
