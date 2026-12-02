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
        private const float MoistureCell = 2f;
        private readonly TerrainData data;
        private readonly Vector3 origin;
        private readonly SourceField source;
        private readonly List<Vector2> trail;
        private readonly float[,] moisture;

        public TerrainField(TerrainData data, Vector3 origin, SourceField source, List<Vector2> trail)
        {
            this.data = data; this.origin = origin; this.source = source; this.trail = trail ?? new List<Vector2>();
            moisture = BuildMoisture();
        }

        /// <summary>Same terrain, different biome source: reuses the moisture grid of an existing field.</summary>
        public TerrainField(TerrainData data, Vector3 origin, SourceField source, List<Vector2> trail, TerrainField shared)
        {
            this.data = data; this.origin = origin; this.source = source; this.trail = trail ?? new List<Vector2>();
            moisture = shared.moisture;
        }

        /// <summary>
        /// Topographic wetness proxy: hollows (lower than their surroundings at 16 m and 40 m) and gentle slopes
        /// hold water; ridges and steep ground drain. A broad noise term stands in for soil variation.
        /// </summary>
        private float[,] BuildMoisture()
        {
            int n = Mathf.CeilToInt(data.size.x / MoistureCell) + 1;
            var grid = new float[n, n];
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = origin.x + i * MoistureCell, z = origin.z + j * MoistureCell;
                float h = Height(x, z), ring = 0;
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI / 4f;
                    ring += Height(x + Mathf.Cos(a) * 16f, z + Mathf.Sin(a) * 16f) * 0.6f
                          + Height(x + Mathf.Cos(a) * 40f, z + Mathf.Sin(a) * 40f) * 0.4f;
                }
                float concavity = ring / 8f - h;
                float slope = Vector3.Angle(Vector3.up, Normal(x, z));
                float soil = Mathf.PerlinNoise(x / 70f + 41.2f, z / 70f - 13.7f) - 0.5f;
                grid[j, i] = Mathf.Clamp01(EcosystemScatter.SmoothStep(-1.5f, 2.5f, concavity)
                    * (1f - 0.5f * EcosystemScatter.SmoothStep(16f, 34f, slope)) + soil * 0.35f);
            }
            return grid;
        }

        public float Height(float x, float z) =>
            origin.y + data.GetInterpolatedHeight((x - origin.x) / data.size.x, (z - origin.z) / data.size.z);

        public Vector3 Normal(float x, float z) =>
            data.GetInterpolatedNormal((x - origin.x) / data.size.x, (z - origin.z) / data.size.z);

        public float ForestBiome(float x, float z) => source.ForestBiome(x, z);
        public float Surface(string id, float x, float z) => source.Surface(id, x, z);
        public float TrailDistance(float x, float z) => EcosystemFieldMath.TrailDistance(trail, x, z);

        public float Moisture(float x, float z)
        {
            int n = moisture.GetLength(0);
            float gx = Mathf.Clamp((x - origin.x) / MoistureCell, 0, n - 1.001f);
            float gz = Mathf.Clamp((z - origin.z) / MoistureCell, 0, n - 1.001f);
            int x0 = (int)gx, z0 = (int)gz;
            float tx = gx - x0, tz = gz - z0;
            return Mathf.Lerp(Mathf.Lerp(moisture[z0, x0], moisture[z0, x0 + 1], tx),
                Mathf.Lerp(moisture[z0 + 1, x0], moisture[z0 + 1, x0 + 1], tx), tz);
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
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }
    }
}
