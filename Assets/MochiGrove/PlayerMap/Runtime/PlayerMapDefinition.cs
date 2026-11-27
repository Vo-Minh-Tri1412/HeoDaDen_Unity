using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.PlayerMap.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Player Map/Map Definition")]
    public sealed class PlayerMapDefinition : ScriptableObject
    {
        [SerializeField] private string islandId;
        [SerializeField] private Texture2D texture;
        [SerializeField] private Texture2D riverOverlay;
        [SerializeField] private Rect worldBounds;
        [SerializeField] private TextAsset biomeRaster;
        [SerializeField] private int biomeRasterSize;
        [SerializeField] private MapRegion[] regions = Array.Empty<MapRegion>();
        [SerializeField] private MapPointOfInterest[] pointsOfInterest = Array.Empty<MapPointOfInterest>();

        private byte[] biomeSamples;

        public string IslandId => islandId;
        public Texture2D Texture => texture;
        public Texture2D RiverOverlay => riverOverlay;
        public Rect WorldBounds => worldBounds;
        public IReadOnlyList<MapRegion> Regions => regions;
        public IReadOnlyList<MapPointOfInterest> PointsOfInterest => pointsOfInterest;

        private void OnEnable() => biomeSamples = null;

        private void OnValidate() => biomeSamples = null;

        // UV is bottom-left based and intentionally unclamped for off-map indicators.
        public Vector2 WorldToUv(Vector3 world) => WorldToUv(new Vector2(world.x, world.z));

        public Vector2 WorldToUv(Vector2 worldXZ) => new Vector2(
            (worldXZ.x - worldBounds.xMin) / worldBounds.width,
            (worldXZ.y - worldBounds.yMin) / worldBounds.height);

        public Vector3 UvToWorld(Vector2 uv, float worldY = 0f) => new Vector3(
            worldBounds.xMin + uv.x * worldBounds.width,
            worldY,
            worldBounds.yMin + uv.y * worldBounds.height);

        public bool ContainsWorld(Vector2 worldXZ) =>
            worldBounds.width > 0f && worldBounds.height > 0f &&
            worldXZ.x >= worldBounds.xMin && worldXZ.x <= worldBounds.xMax &&
            worldXZ.y >= worldBounds.yMin && worldXZ.y <= worldBounds.yMax;

        public MapBiome BiomeAt(Vector3 world)
        {
            var worldXZ = new Vector2(world.x, world.z);
            if (!ContainsWorld(worldXZ) || biomeRaster == null || biomeRasterSize <= 0)
                return MapBiome.OutsideMap;

            biomeSamples ??= biomeRaster.bytes;
            if ((long)biomeRasterSize * biomeRasterSize != biomeSamples.Length)
                return MapBiome.OutsideMap;

            Vector2 uv = WorldToUv(worldXZ);
            int x = Mathf.Min(Mathf.FloorToInt(uv.x * biomeRasterSize), biomeRasterSize - 1);
            int z = Mathf.Min(Mathf.FloorToInt(uv.y * biomeRasterSize), biomeRasterSize - 1);
            return (MapBiome)biomeSamples[z * biomeRasterSize + x];
        }

        // Review regions have rectangular source extents and can overlap.
        // Prefer the closest center relative to the size of its region.
        public MapRegion RegionAt(Vector3 world)
        {
            if (BiomeAt(world) <= MapBiome.Water)
                return null;

            var worldXZ = new Vector2(world.x, world.z);
            MapRegion bestRegion = null;
            float bestScore = float.PositiveInfinity;
            foreach (MapRegion region in regions)
            {
                if (region == null)
                    continue;

                Rect bounds = region.WorldBounds;
                if (!bounds.Contains(worldXZ))
                    continue;

                Vector2 offset = worldXZ - bounds.center;
                float x = offset.x / bounds.width;
                float z = offset.y / bounds.height;
                float score = x * x + z * z;
                if (score < bestScore)
                {
                    bestScore = score;
                    bestRegion = region;
                }
            }

            return bestRegion;
        }

        // Clockwise compass degrees from +Z (north). Use -yaw for a north-up uGUI arrow.
        public static float CompassYawDegrees(Vector3 worldForward) =>
            Mathf.Repeat(Mathf.Atan2(worldForward.x, worldForward.z) * Mathf.Rad2Deg, 360f);

        public static float DistanceMeters(Vector3 from, Vector2 toXZ) =>
            Vector2.Distance(new Vector2(from.x, from.z), toXZ);
    }
}
