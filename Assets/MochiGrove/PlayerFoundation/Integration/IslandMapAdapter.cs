using System;
using System.Collections.Generic;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerMap.Runtime;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Integration
{
    public sealed class IslandMapAdapter : MonoBehaviour, IPlayerMapSource
    {
        [SerializeField] private PlayerMapDefinition definition;
        private PlayerMapPoint[] points;
        public Texture2D Texture => definition ? definition.Texture : null;
        public Rect WorldXZ => definition.WorldBounds;
        public Vector2 WorldToUv(Vector3 world) => definition.WorldToUv(world);
        public Vector3 UvToWorld(Vector2 uv, float y) => definition.UvToWorld(uv, y);
        public string RegionAt(Vector3 world) => definition.RegionAt(world)?.Label ?? "";
        public IReadOnlyList<PlayerMapPoint> Points => points ?? Array.Empty<PlayerMapPoint>();

        private void Awake()
        {
            if (!definition || !definition.Texture || definition.WorldBounds.width <= 0 || definition.WorldBounds.height <= 0)
                throw new InvalidOperationException("Foundation requires the baked v004 PlayerMapDefinition.");
            var list = new List<PlayerMapPoint>();
            foreach (var poi in definition.PointsOfInterest)
            {
                if (poi == null) continue;
                list.Add(new PlayerMapPoint(poi.Id, poi.Label, poi.Filter.ToString(),
                    new Vector3(poi.WorldXZ.x, 0, poi.WorldXZ.y)));
            }
            points = list.ToArray();
        }
    }
}
