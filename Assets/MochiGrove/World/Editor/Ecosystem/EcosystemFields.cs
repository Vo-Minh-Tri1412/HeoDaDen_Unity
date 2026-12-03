using System;
using System.Collections.Generic;
using System.IO;
using MochiGrove.World.Runtime.Ecosystem;
using UnityEngine;

namespace MochiGrove.World.Editor.Ecosystem
{
    /// <summary>Bilinear reads of the v005 source heightfield and biome masks in island world coordinates.</summary>
    internal sealed class SourceField
    {
        private readonly SourceRasterSet source;
        private readonly int forest, open;
        private readonly double half;
        private readonly Dictionary<string, int> surfaces = new Dictionary<string, int>(StringComparer.Ordinal);

        public SourceField(SourceRasterSet source, string forestSurface, string openSurface)
        {
            this.source = source;
            for (int i = 0; i < source.Surfaces.Length; i++) surfaces[source.Surfaces[i]] = i;
            forest = Array.IndexOf(source.Surfaces, forestSurface);
            open = Array.IndexOf(source.Surfaces, openSurface);
            if (forest < 0 || open < 0) throw new InvalidDataException("Source has no surface " + forestSurface + "/" + openSurface);
            half = source.CellsPerAxis * (source.CellResolution - 1) * source.Spacing * 0.5;
        }

        /// <summary>Base elevation with the island relief rules applied (what every cell and slice is built from).</summary>
        public float ReliefElevation(float x, float z, TerrainRelief relief) =>
            relief == null ? Elevation(x, z) : relief.Apply(x, z, Elevation(x, z), Biomes(x, z));

        public ReliefBiomes Biomes(float x, float z) => new ReliefBiomes(Surface("Snow", x, z), Surface("Forest", x, z),
            Surface("Meadow", x, z), Surface("Rock", x, z), Surface("Tundra", x, z));

        public float Elevation(float x, float z)
        {
            double rx = (x + half) / source.Spacing, rz = (z + half) / source.Spacing;
            int last = source.Resolution - 1;
            int x0 = Math.Clamp((int)Math.Floor(rx), 0, last), z0 = Math.Clamp((int)Math.Floor(rz), 0, last);
            int x1 = Math.Min(x0 + 1, last), z1 = Math.Min(z0 + 1, last);
            float tx = (float)(rx - x0), tz = (float)(rz - z0);
            return Mathf.Lerp(Mathf.Lerp(source.Elevation(x0, z0), source.Elevation(x1, z0), tx),
                Mathf.Lerp(source.Elevation(x0, z1), source.Elevation(x1, z1), tx), tz);
        }

        public float ForestBiome(float x, float z)
        {
            double rx = (x + half) / source.Spacing, rz = (z + half) / source.Spacing;
            float f = source.SampleMask(forest, rx, rz), o = source.SampleMask(open, rx, rz);
            return f + o <= 0.001f ? 0f : f / (f + o);
        }

        /// <summary>0..1 weight of a named source surface mask (Forest, Meadow, Snow, Tundra, Rock...).</summary>
        public float Surface(string id, float x, float z)
        {
            if (!surfaces.TryGetValue(id, out int index)) return 0f;
            double rx = (x + half) / source.Spacing, rz = (z + half) / source.Spacing;
            return source.SampleMask(index, rx, rz) / 255f;
        }
    }

    /// <summary>A terrain is the ground truth for placement heights and normals; moisture is derived from it.</summary>
    internal sealed class TerrainField : IEcosystemField
    {
        private readonly TerrainData data;
        private readonly Vector3 origin;
        private readonly SourceField source;
        private readonly List<Vector2> trail;
        private readonly Vector3[,] topography;
        private readonly Vector2 gridOrigin;
        private readonly float gridStep;
        private readonly float padding;
        private readonly TerrainRelief relief;

        public TerrainField(TerrainData data, Vector3 origin, SourceField source, List<Vector2> trail,
            TerrainField shared = null, float gridStep = 4f, float padding = 0f, TerrainRelief relief = null)
        {
            this.data = data;
            this.origin = origin;
            this.source = source;
            this.trail = trail;
            this.gridStep = shared?.gridStep ?? gridStep;
            this.padding = shared?.padding ?? padding;
            this.relief = shared?.relief ?? relief;
            gridOrigin = new Vector2(Mathf.Floor((origin.x - this.padding) / this.gridStep),
                Mathf.Floor((origin.z - this.padding) / this.gridStep)) * this.gridStep;
            topography = shared?.topography ?? BuildTopography();
        }

        // A world-aligned stencil on the source elevation reads past tile boundaries. Tile resolution, relief
        // noise and preview trails cannot move a ridge into a hollow in a different bake.
        private Vector3[,] BuildTopography()
        {
            int nx = Mathf.CeilToInt((origin.x + data.size.x + padding - gridOrigin.x) / gridStep) + 1;
            int nz = Mathf.CeilToInt((origin.z + data.size.z + padding - gridOrigin.y) / gridStep) + 1;
            var grid = new Vector3[nz, nx];
            for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                float x = gridOrigin.x + i * gridStep, z = gridOrigin.y + j * gridStep;
                float h = source.Elevation(x, z);
                const float near = 12f, far = 36f;
                float west = source.Elevation(x - near, z), east = source.Elevation(x + near, z);
                float south = source.Elevation(x, z - near), north = source.Elevation(x, z + near);
                float nearRing = (west + east + south + north) * 0.25f;
                float farRing = (source.Elevation(x - far, z) + source.Elevation(x + far, z)
                               + source.Elevation(x, z - far) + source.Elevation(x, z + far)) * 0.25f;
                float hollow = Mathf.Clamp(((nearRing - h) * 0.7f + (farRing - h) * 0.3f) / 3f, -1f, 1f);
                var gradient = new Vector2(east - west, north - south) / (2f * near);
                float aspect = Mathf.Clamp(-gradient.y * 2.5f, -1f, 1f);
                float soil = Mathf.PerlinNoise(x / 70f + 41.2f, z / 70f - 13.7f) - 0.5f;
                float moisture = Mathf.Clamp01(0.48f + hollow * 0.36f + aspect * 0.17f + soil * 0.32f
                    - 0.2f * EcosystemScatter.SmoothStep(0.28f, 0.7f, gradient.magnitude));
                grid[j, i] = new Vector3(aspect, hollow, moisture);
            }
            return grid;
        }

        public float Height(float x, float z)
        {
            float u = (x - origin.x) / data.size.x, v = (z - origin.z) / data.size.z;
            return relief != null && Outside(u, v) ? source.ReliefElevation(x, z, relief) : origin.y + data.GetInterpolatedHeight(u, v);
        }

        public Vector3 Normal(float x, float z)
        {
            float u = (x - origin.x) / data.size.x, v = (z - origin.z) / data.size.z;
            if (relief == null || !Outside(u, v)) return data.GetInterpolatedNormal(u, v);
            float step = data.heightmapScale.x;
            float dx = source.ReliefElevation(x - step, z, relief) - source.ReliefElevation(x + step, z, relief);
            float dz = source.ReliefElevation(x, z - step, relief) - source.ReliefElevation(x, z + step, relief);
            return new Vector3(dx, 2f * step, dz).normalized;
        }

        private static bool Outside(float u, float v) => u < 0 || u > 1 || v < 0 || v > 1;

        public float ForestBiome(float x, float z) => source.ForestBiome(x, z);
        public float Surface(string id, float x, float z) => source.Surface(id, x, z);
        public float TrailDistance(float x, float z) => EcosystemFieldMath.TrailDistance(trail, x, z);

        public float Moisture(float x, float z) => Topography(x, z).Moisture;

        public EcosystemTopography Topography(float x, float z)
        {
            float gx = Mathf.Clamp((x - gridOrigin.x) / gridStep, 0, topography.GetLength(1) - 1.001f);
            float gz = Mathf.Clamp((z - gridOrigin.y) / gridStep, 0, topography.GetLength(0) - 1.001f);
            int x0 = (int)gx, z0 = (int)gz;
            float tx = gx - x0, tz = gz - z0;
            var value = Vector3.Lerp(Vector3.Lerp(topography[z0, x0], topography[z0, x0 + 1], tx),
                Vector3.Lerp(topography[z0 + 1, x0], topography[z0 + 1, x0 + 1], tx), tz);
            return new EcosystemTopography(value.x, value.y, value.z);
        }
    }

    internal static class EcosystemFieldMath
    {
        public static float TrailDistance(List<Vector2> trail, float x, float z)
        {
            if (trail == null || trail.Count < 2) return float.PositiveInfinity;
            var p = new Vector2(x, z);
            float best = float.PositiveInfinity;
            for (int i = 1; i < trail.Count; i++)
            {
                var a = trail[i - 1];
                var ab = trail[i] - a;
                float t = ab.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0;
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }
    }
}
