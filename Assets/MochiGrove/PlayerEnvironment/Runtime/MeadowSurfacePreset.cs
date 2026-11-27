using System;
using UnityEngine;

namespace MochiGrove.PlayerEnvironment.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Environment/Meadow Surface Preset")]
    public sealed class MeadowSurfacePreset : ScriptableObject
    {
        [SerializeField] private Vector2Int cell = new Vector2Int(4, 3);
        [SerializeField] private TerrainLayer meadow;
        [SerializeField] private TerrainLayer soil;
        [SerializeField] private TerrainLayer rock;
        [SerializeField] private Vector2 blendCenter = new Vector2(200, -1300);
        [SerializeField, Min(1)] private float blendRadius = 80f;
        [SerializeField, Range(0, .4f)] private float soilReveal = .24f;

        [SerializeField, Min(1)] private float basemapDistance = 110f;

        internal Vector2Int Cell => cell;
        internal float BasemapDistance => basemapDistance;

        internal void Apply(TerrainData data, string[] surfaceIds, Vector3 origin)
        {
            var layers = data.terrainLayers;
            int grassIndex = Array.IndexOf(surfaceIds, "Meadow");
            int soilIndex = Array.IndexOf(surfaceIds, "Arid");
            int rockIndex = Array.IndexOf(surfaceIds, "Rock");
            if (surfaceIds.Length != layers.Length ||
                grassIndex < 0 || soilIndex < 0 || rockIndex < 0 ||
                meadow == null || soil == null || rock == null)
                throw new InvalidOperationException("Meadow requires matching Meadow, Arid and Rock terrain layers.");

            layers[grassIndex] = meadow;
            layers[soilIndex] = soil;
            layers[rockIndex] = rock;
            data.terrainLayers = layers;

            if (soilReveal > 0f)
                BlendSoil(data, origin, grassIndex, soilIndex);
            data.SetBaseMapDirty();
        }

        private void BlendSoil(TerrainData data, Vector3 origin, int grassIndex, int soilIndex)
        {
            // Sample the existing splat grid so rock, sand and forest keep their authored weights.
            float stepX = data.size.x / (data.alphamapWidth - 1);
            float stepZ = data.size.z / (data.alphamapHeight - 1);
            int minX = Mathf.Max(0, Mathf.FloorToInt((blendCenter.x - blendRadius - origin.x) / stepX));
            int minZ = Mathf.Max(0, Mathf.FloorToInt((blendCenter.y - blendRadius - origin.z) / stepZ));
            int maxX = Mathf.Min(data.alphamapWidth - 1, Mathf.CeilToInt((blendCenter.x + blendRadius - origin.x) / stepX));
            int maxZ = Mathf.Min(data.alphamapHeight - 1, Mathf.CeilToInt((blendCenter.y + blendRadius - origin.z) / stepZ));
            if (minX > maxX || minZ > maxZ)
                return;

            int width = maxX - minX + 1;
            int height = maxZ - minZ + 1;
            var weights = data.GetAlphamaps(minX, minZ, width, height);
            for (int z = 0; z < height; z++)
            for (int x = 0; x < width; x++)
            {
                float dx = origin.x + (minX + x) * stepX - blendCenter.x;
                float dz = origin.z + (minZ + z) * stepZ - blendCenter.y;
                float radiusFraction = Mathf.Sqrt(dx * dx + dz * dz) / blendRadius;
                float envelope = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.38f, 1f, radiusFraction));
                float broad = Mathf.PerlinNoise(11.8f + dx / 34f, 23.4f + dz / 34f);
                float fine = Mathf.PerlinNoise(31.2f + dx / 13f, 52.3f + dz / 13f);
                float patch = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.35f, .73f, .76f * broad + .24f * fine));
                float transfer = weights[z, x, grassIndex] * envelope * patch * soilReveal;
                weights[z, x, grassIndex] -= transfer;
                weights[z, x, soilIndex] += transfer;
            }

            data.SetAlphamaps(minX, minZ, weights);
        }
    }
}
