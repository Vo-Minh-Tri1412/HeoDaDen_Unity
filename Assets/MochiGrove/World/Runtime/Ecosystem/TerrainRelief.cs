using System;
using UnityEngine;

namespace MochiGrove.World.Runtime.Ecosystem
{
    /// <summary>Biome weights at a point, from the source surface masks (0..1 each).</summary>
    public readonly struct ReliefBiomes
    {
        public readonly float Snow, Forest, Meadow, Rock, Tundra;
        public ReliefBiomes(float snow, float forest, float meadow, float rock, float tundra)
        {
            Snow = snow; Forest = forest; Meadow = meadow; Rock = rock; Tundra = tundra;
        }
    }

    /// <summary>
    /// Landform detail layered on top of the coarse island heightfield. The source heightfield is smooth at the scale
    /// a player walks (4 m samples, broad slopes), so mountains read as ramps and plateaus as flat sheets. This adds,
    /// in proportion to how mountainous the biome is:
    ///  - ridges and spurs (domain-warped ridged noise),
    ///  - stepped cliff bands (terracing: flat benches separated by steep risers),
    ///  - gullies cut into slopes,
    ///  - rock knolls / tors,
    /// and only a gentle swell on the plains. It is a pure function of world position and biome weights, so it is
    /// identical for every cell that samples a point and tiles seamlessly across the whole island.
    /// </summary>
    [Serializable]
    public sealed class TerrainRelief
    {
        [Header("How mountainous each biome is (0..1)")]
        public float snowRugged = 1f;
        public float tundraRugged = 0.8f;
        public float rockRugged = 1f;
        public float forestRugged = 0.75f;
        public float meadowRugged = 0.06f;

        [Header("Ridges")]
        public float ridgeScaleMetres = 240f;
        public float ridgeHeightMetres = 38f;

        [Header("Cliff bands (terraces)")]
        public float terraceStepMetres = 24f;
        [Range(0, 1)] public float terraceCoverage = 0.42f;
        [Tooltip("How much of each step is a steep riser (smaller = taller cliffs, wider benches).")]
        [Range(0.05f, 0.6f)] public float terraceRiser = 0.3f;

        [Tooltip("Terrace weight retained in snow and tundra.")]
        [Range(0, 1)] public float coldTerraceRetention;
        [Tooltip("Elevation range (metres) over which neighbouring high rock also loses terracing.")]
        public Vector2 alpineElevationMetres = new Vector2(950f, 1150f);
        [Tooltip("Fraction of gully depth retained on cold slopes.")]
        [Range(0, 1)] public float coldGullyRetention = 0.52f;

        [Header("Gullies")]
        public float gullyScaleMetres = 420f;
        public float gullyDepthMetres = 12f;

        [Header("Knolls and tors")]
        public float knollScaleMetres = 55f;
        public float knollHeightMetres = 5f;

        [Header("Plains swell")]
        public float swellScaleMetres = 110f;
        public float swellHeightMetres = 3f;

        public float Ruggedness(ReliefBiomes b) => Mathf.Clamp01(
            b.Snow * snowRugged + b.Tundra * tundraRugged + b.Rock * rockRugged + b.Forest * forestRugged + b.Meadow * meadowRugged);

        /// <summary>Final elevation for a base elevation at world (x, z).</summary>
        public float Apply(float x, float z, float baseElevation, ReliefBiomes biomes)
        {
            float rugged = Ruggedness(biomes);
            float cold = Mathf.Max(Mathf.Clamp01(biomes.Snow + biomes.Tundra),
                Smooth(alpineElevationMetres.x, alpineElevationMetres.y, baseElevation));

            // Domain warp keeps ridges and gullies from looking like noise stripes.
            float wx = x + (Mathf.PerlinNoise(x / 310f + 3.1f, z / 310f - 7.4f) - 0.5f) * 160f;
            float wz = z + (Mathf.PerlinNoise(x / 310f - 11.2f, z / 310f + 5.6f) - 0.5f) * 160f;

            // Ridges: sharp crests, broad troughs.
            float ridge = 0, amplitude = 1, norm = 0, frequency = 1f / ridgeScaleMetres;
            for (int octave = 0; octave < 3; octave++)
            {
                float n = Mathf.PerlinNoise(wx * frequency + octave * 19.3f, wz * frequency - octave * 7.7f);
                float r = 1f - Mathf.Abs(2f * n - 1f);
                ridge += r * r * amplitude;
                norm += amplitude;
                amplitude *= 0.45f;
                frequency *= 2.1f;
            }
            ridge = ridge / norm;
            float h = baseElevation + (ridge - 0.35f) * ridgeHeightMetres * rugged;

            // Gullies: narrow channels along the zero lines of a warped noise.
            float g = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(wx / gullyScaleMetres + 41f, wz / gullyScaleMetres - 23f) - 1f);
            h -= Smooth(Mathf.Lerp(0.9f, 0.80f, cold), 1f, g) * gullyDepthMetres * rugged
                * Mathf.Lerp(1f, coldGullyRetention, cold);

            // Knolls and tors.
            float k = Mathf.PerlinNoise(x / knollScaleMetres + 71f, z / knollScaleMetres - 13f);
            h += Smooth(0.6f, 0.85f, k) * knollHeightMetres * Mathf.Max(rugged, 0.25f);

            // Cliff bands: terrace part of the mountainous ground into benches and steep risers.
            float coverage = Smooth(1f - terraceCoverage - 0.08f, 1f - terraceCoverage + 0.08f,
                Mathf.PerlinNoise(x / 520f - 33f, z / 520f + 17f));
            float terraceWeight = coverage * Smooth(0.35f, 0.7f, rugged)
                * Mathf.Lerp(1f, coldTerraceRetention, cold);
            if (terraceWeight > 0.001f)
            {
                float step = terraceStepMetres * Mathf.Lerp(0.7f, 1.3f, Mathf.PerlinNoise(x / 700f + 5f, z / 700f + 9f));
                // Tilt the bands so cliff lines cross the contours instead of tracing them like a staircase.
                float tilt = (Mathf.PerlinNoise(x / 190f + 2.3f, z / 190f - 4.1f) - 0.5f) * step * 1.6f;
                float t = (h + tilt) / step;
                float floor = Mathf.Floor(t);
                float stepped = (floor + Smooth(1f - terraceRiser, 1f, t - floor)) * step - tilt;
                h = Mathf.Lerp(h, stepped, terraceWeight * 0.65f); // partial: risers stay steep but benches keep the slope's lean
            }

            // Plains: gentle swell and hollows.
            float swell = (Mathf.PerlinNoise(x / swellScaleMetres + 13f, z / swellScaleMetres + 29f) - 0.5f) * 2f
                          + (Mathf.PerlinNoise(x / (swellScaleMetres * 0.3f) - 5f, z / (swellScaleMetres * 0.3f) + 2f) - 0.5f) * 0.6f;
            h += swell * swellHeightMetres * biomes.Meadow;
            return h;
        }

        private static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }
    }
}
