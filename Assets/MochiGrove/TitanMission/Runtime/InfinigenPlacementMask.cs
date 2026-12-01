using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    /// <summary>Deterministic 2D FBM placement mask ported from Infinigen core/placement/density.py (BSD 3-Clause).</summary>
    public static class InfinigenPlacementMask
    {
        /// <summary>
        /// Evaluates Perlin/gradient FBM centered around 0.5 matching Blender NoiseTexture statistics.
        /// Note: Unity's Mathf.PerlinNoise averages ~0.465 with tight extremes; we normalize and expand around 0.5
        /// across 3 octaves so Infinigen thresholds (0.35..0.65) carve authentic patches & clearings.
        /// </summary>
        public static float Noise01(float x, float z, float scale, int seedOffset)
        {
            float s = Mathf.Max(0.0005f, scale);
            float ox = (seedOffset * 73.137f) % 4096f + 137.41f;
            float oz = (seedOffset * 139.893f) % 4096f + 291.73f;

            float sx = x * s + ox;
            float sz = z * s + oz;
            float n0 = SampleSmoothNoise(sx, sz);
            float n1 = SampleSmoothNoise(sx * 2.03f + 31.7f, sz * 2.03f + 17.3f);
            float n2 = SampleSmoothNoise(sx * 4.07f + 71.1f, sz * 4.07f + 53.9f);

            float fbm = n0 * 0.62f + n1 * 0.26f + n2 * 0.12f;
            return Mathf.Clamp01((fbm - 0.5f) * 1.45f + 0.5f);
        }

        public static bool Evaluate(Vector3 worldPos, float normalY, in InfinigenMaskParams p, out float taperScalar)
        {
            taperScalar = 0f;
            if (normalY < p.NormalThresh || normalY > p.NormalThreshHigh)
                return false;

            float n = Noise01(worldPos.x, worldPos.z, p.Scale, p.SeedOffset);
            if (n <= p.SelectThresh)
                return false;

            taperScalar = Mathf.SmoothStep(p.SelectThresh, 0.75f, n);
            return true;
        }

        private static float SampleSmoothNoise(float x, float z)
        {
            int ix = Mathf.FloorToInt(x);
            int iz = Mathf.FloorToInt(z);
            float fx = x - ix;
            float fz = z - iz;
            float ux = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f);
            float uz = fz * fz * fz * (fz * (fz * 6f - 15f) + 10f);

            float a = Hash01(ix, iz);
            float b = Hash01(ix + 1, iz);
            float c = Hash01(ix, iz + 1);
            float d = Hash01(ix + 1, iz + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, ux), uz);
        }

        private static float Hash01(int x, int z)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)z * 668265263u + 1442695041u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0x00FFFFFFu) / 16777215f;
            }
        }
    }
}
