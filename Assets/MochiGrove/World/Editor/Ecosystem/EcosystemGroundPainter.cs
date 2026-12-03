using System;
using System.Collections.Generic;
using MochiGrove.World.Runtime.Ecosystem;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.World.Editor.Ecosystem
{
    /// <summary>Writes one composited ground palette for slices, backdrop terrain and island cells.</summary>
    internal static class EcosystemGroundPainter
    {
        // Colour variants use the existing thermal material for their underlying cover.
        internal static readonly string[] PhysicalSurfaces =
            { "Snow", "Rock", "Arid", "Sand", "Tundra", "Meadow", "Meadow", "Meadow", "Forest", "Forest", "Forest" };

        public static void Paint(TerrainData data, Vector3 origin, TerrainField field, IReadOnlyList<EcosystemScatter> stands,
            EcosystemGroundPalette palette, float trailWidth = 0f, bool estimateCanopy = false,
            Func<TerrainLayer, TerrainLayer> layerForTerrain = null)
        {
            var layers = new[]
            {
                palette.snow, palette.rock, palette.arid, palette.sand, palette.tundra,
                palette.dryGrass, palette.freshGrass, palette.dampGrass, palette.litter, palette.moss, palette.trail
            };
            data.terrainLayers = layerForTerrain == null ? layers : Array.ConvertAll(layers, layerForTerrain.Invoke);
            int n = data.alphamapResolution;
            var maps = new float[n, n, layers.Length];
            float stepX = data.size.x / n, stepZ = data.size.z / n;
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = origin.x + (i + 0.5f) * stepX, z = origin.z + (j + 0.5f) * stepZ;
                var topo = field.Topography(x, z);
                float breakup = Mathf.PerlinNoise(x / 3.1f + 5.3f, z / 3.1f - 1.7f) - 0.5f;
                float patchSize = palette.moisturePatchMetres;
                float rolling = Mathf.PerlinNoise(x / patchSize - 8.2f, z / patchSize + 7.1f) - 0.5f;
                float snow = field.Surface("Snow", x, z), sourceRock = field.Surface("Rock", x, z);
                float arid = field.Surface("Arid", x, z), sand = field.Surface("Sand", x, z);
                float tundra = field.Surface("Tundra", x, z);
                float meadow = field.Surface("Meadow", x, z) + field.Surface("Forest", x, z);
                float total = snow + sourceRock + arid + sand + tundra + meadow;
                if (total < 0.001f) total = meadow = 1f;

                float uncovered = 1f;
                float standCover = 0f;
                foreach (var stand in stands)
                {
                    float potential = stand.ExpectedCanopy(x, z);
                    standCover = Mathf.Max(standCover, potential);
                    if (!estimateCanopy) uncovered *= 1f - stand.CanopyCoverage(x, z);
                }
                float canopy = estimateCanopy ? standCover : 1f - uncovered;
                // Slow variation follows stands and landforms. Local canopy leaves a softer trace below it.
                float litterShare = EcosystemScatter.SmoothStep(0.18f, 0.8f, Mathf.Lerp(standCover, canopy, 0.35f));
                float mossShare = palette.mossCover * EcosystemScatter.SmoothStep(0.42f, 0.84f, topo.Moisture);
                float wetness = Mathf.Clamp01(Mathf.Lerp(0.5f, topo.Moisture, 0.65f) + rolling * 0.38f + standCover * 0.07f);
                float dry = 1f - EcosystemScatter.SmoothStep(0.22f, 0.48f, wetness);
                float damp = EcosystemScatter.SmoothStep(0.5f, 0.8f, wetness);

                float slope = Vector3.Angle(Vector3.up, field.Normal(x, z));
                float exposure = slope - topo.Hollow * palette.crestExposureDegrees + breakup * palette.rockEdgeBreakupDegrees;
                float rock = EcosystemScatter.SmoothStep(palette.rockSlope.x, palette.rockSlope.y, exposure);
                float trail = trailWidth > 0f ? 1f - EcosystemScatter.SmoothStep(trailWidth * 0.45f, trailWidth * 0.45f + 1.3f,
                    field.TrailDistance(x, z) + breakup * 0.9f) : 0f;
                float baseWeight = (1f - trail) * (1f - rock) / total;
                float vegetated = meadow * baseWeight;
                float grass = vegetated * (1f - litterShare);
                maps[j, i, 0] = snow * baseWeight;
                maps[j, i, 1] = sourceRock * baseWeight + rock * (1f - trail);
                maps[j, i, 2] = arid * baseWeight;
                maps[j, i, 3] = sand * baseWeight;
                maps[j, i, 4] = tundra * baseWeight;
                maps[j, i, 5] = grass * dry;
                maps[j, i, 6] = grass * (1f - dry - damp);
                maps[j, i, 7] = grass * damp;
                maps[j, i, 8] = vegetated * litterShare * (1f - mossShare);
                maps[j, i, 9] = vegetated * litterShare * mossShare;
                maps[j, i, 10] = trail;
            }
            data.SetAlphamaps(0, 0, maps);
            EditorUtility.SetDirty(data);
        }
    }
}
