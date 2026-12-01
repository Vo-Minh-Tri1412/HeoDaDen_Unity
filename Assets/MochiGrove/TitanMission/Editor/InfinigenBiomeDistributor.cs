using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Editor
{
    /// <summary>
    /// Multi-species ecological distributor ported from Infinigen's generate_nature.py + base_nature.gin + scene_types/*.gin (BSD 3-Clause).
    /// Distributes CliffLedges -> Boulders -> Multi-Species Trees -> ChoppedTrees -> Edge Bushes -> Ferns -> Monocots -> Herbs -> Mushrooms -> Pinecones.
    /// </summary>
    public static class InfinigenBiomeDistributor
    {
        private readonly struct TreeSpeciesSpec
        {
            public readonly string[] Prefabs;
            public readonly InfinigenMaskParams Mask;
            public readonly float MinScale, MaxScale, Clearance, OccupiedRadius;
            public readonly bool AllowInSnow, RequireSnowOrHighland, IsConifer;
            public readonly string RootPrefab;
            public readonly float RootChance, MinScaleForRoots;
            public readonly int EdgeMinDist, EdgeMaxDist;

            public TreeSpeciesSpec(
                string[] prefabs, InfinigenMaskParams mask, float minScale, float maxScale,
                float clearance, float occupiedRadius, bool allowInSnow, bool requireSnowOrHighland,
                bool isConifer, string rootPrefab = null, float rootChance = 0f, float minScaleForRoots = 1.25f,
                int edgeMinDist = 0, int edgeMaxDist = 0)
            {
                Prefabs = prefabs; Mask = mask; MinScale = minScale; MaxScale = maxScale;
                Clearance = clearance; OccupiedRadius = occupiedRadius;
                AllowInSnow = allowInSnow; RequireSnowOrHighland = requireSnowOrHighland;
                IsConifer = isConifer; RootPrefab = rootPrefab;
                RootChance = rootChance; MinScaleForRoots = minScaleForRoots;
                EdgeMinDist = edgeMinDist; EdgeMaxDist = edgeMaxDist;
            }
        }

        public static List<string> BuildPlacementCsv(
            IReadOnlyList<string> preservedRows,
            IReadOnlyList<WorldDressingZone> zones,
            IReadOnlyList<Vector2> reservedZones,
            Func<Vector2, Vector3> sampleGround,
            Func<Vector3, bool> inWorld,
            Func<Vector3, bool> inChannel,
            Func<Vector3, bool> onTrail,
            Func<Vector2, WorldBiomeWeights> sampleBiome,
            int seed = 40042026,
            float minClearanceFromSpawn = 16f,
            float reservedZoneRadius = 6.5f)
        {
            var rows = new List<string>(preservedRows);
            var occupied = new List<(Vector2 pos, float radius)>();
            var treePositions = new List<Vector2>();
            var coniferPositions = new List<Vector2>();

            foreach (string line in preservedRows.Skip(1))
            {
                string[] cols = line.Split(',');
                if (cols.Length == 6 &&
                    float.TryParse(cols[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float px) &&
                    float.TryParse(cols[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float pz))
                {
                    bool large = cols[1].IndexOf("Tree", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 cols[1].IndexOf("Spruce", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 cols[1].IndexOf("Sapling", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 cols[1].IndexOf("Cliff", StringComparison.OrdinalIgnoreCase) >= 0;
                    occupied.Add((new Vector2(px, pz), large ? 3.8f : 1.6f));
                }
            }

            var rng = new System.Random(seed);
            int seq = 1;

            var cliffMask = new InfinigenMaskParams(scale: 0.04f, selectThresh: 0.48f, normalThresh: 0.56f, normalThreshHigh: 0.90f, seedOffset: 17);
            var boulderSpecies = new[]
            {
                (prefabs: new[] { "Boulder", "CrackedBoulder" }, mask: new InfinigenMaskParams(0.05f, 0.52f, 0.68f, 2f, 31), minS: 0.72f, maxS: 1.42f, clr: 2.2f, occ: 1.8f, noSnow: false),
                (prefabs: new[] { "MossRockCluster", "FernBoulder" }, mask: new InfinigenMaskParams(0.05f, 0.54f, 0.70f, 2f, 43), minS: 0.92f, maxS: 1.48f, clr: 2.8f, occ: 2.4f, noSnow: true),
                (prefabs: new[] { "CoastalBoulder" }, mask: new InfinigenMaskParams(0.05f, 0.56f, 0.66f, 2f, 59), minS: 1.15f, maxS: 1.85f, clr: 3.0f, occ: 2.5f, noSnow: false)
            };

            var treeSpecs = new[]
            {
                new TreeSpeciesSpec(
                    new[] { "OakTree", "BirchTree", "Tree", "TwistedTree" },
                    new InfinigenMaskParams(0.022f, 0.46f, 0.76f, 2f, 101),
                    0.92f, 1.58f, 4.6f, 3.8f, allowInSnow: false, requireSnowOrHighland: false, isConifer: false,
                    rootPrefab: "ExposedRoots", rootChance: 0.40f, minScaleForRoots: 1.25f),
                new TreeSpeciesSpec(
                    new[] { "TallSpruce", "PineSpruce", "Spruce" },
                    new InfinigenMaskParams(0.028f, 0.46f, 0.74f, 2f, 137),
                    0.90f, 1.65f, 4.2f, 3.5f, allowInSnow: true, requireSnowOrHighland: false, isConifer: true,
                    rootPrefab: "ExposedRoots", rootChance: 0.30f, minScaleForRoots: 1.25f),
                new TreeSpeciesSpec(
                    new[] { "Sapling" },
                    new InfinigenMaskParams(0.036f, 0.49f, 0.78f, 2f, 173),
                    0.72f, 1.04f, 3.0f, 2.5f, allowInSnow: false, requireSnowOrHighland: false, isConifer: false,
                    edgeMinDist: 3, edgeMaxDist: 16)
            };

            var choppedMask = new InfinigenMaskParams(0.06f, 0.50f, 0.75f, 2f, 211);
            var bushMaskA = new InfinigenMaskParams(0.045f, 0.48f, 0.72f, 2f, 251);
            var bushMaskB = new InfinigenMaskParams(0.048f, 0.50f, 0.72f, 2f, 281);
            var fernMask = new InfinigenMaskParams(0.08f, 0.52f, 0.72f, 2f, 313);
            var monocotMask = new InfinigenMaskParams(0.09f, 0.50f, 0.72f, 2f, 353);
            var herbMask = new InfinigenMaskParams(0.08f, 0.52f, 0.74f, 2f, 397);
            var mushroomMask = new InfinigenMaskParams(0.10f, 0.53f, 0.75f, 2f, 439);
            var pineconeMask = new InfinigenMaskParams(0.10f, 0.52f, 0.72f, 2f, 479);

            bool PointAllowed(float x, float z, float clearance, out Vector3 ground, out Vector3 normal, out WorldBiomeWeights biome)
            {
                ground = default; normal = Vector3.up; biome = default;
                var pt2 = new Vector2(x, z);
                if (Vector2.Distance(pt2, new Vector2(2080f, 4786f)) < minClearanceFromSpawn) return false;
                if (reservedZones != null)
                {
                    for (int i = 0; i < reservedZones.Count; i++)
                        if (Vector2.Distance(pt2, reservedZones[i]) < reservedZoneRadius) return false;
                }
                for (int i = 0; i < occupied.Count; i++)
                    if (Vector2.Distance(pt2, occupied[i].pos) < Math.Max(clearance, occupied[i].radius)) return false;

                var probe = new Vector3(x, 0f, z);
                if (!inWorld(probe)) return false;
                ground = sampleGround(pt2);
                if (inChannel != null && inChannel(ground)) return false;
                if (onTrail != null && onTrail(ground)) return false;

                float dx = sampleGround(new Vector2(x + 1f, z)).y - sampleGround(new Vector2(x - 1f, z)).y;
                float dz = sampleGround(new Vector2(x, z + 1f)).y - sampleGround(new Vector2(x, z - 1f)).y;
                normal = new Vector3(-dx, 2f, -dz).normalized;
                biome = sampleBiome != null ? sampleBiome(pt2) : new WorldBiomeWeights(1f, 0f, 0f, 0f, 0f);
                return true;
            }

            foreach (var zone in zones)
            {
                // Stage 1: CliffLedges (rocky steep slopes & outcrops; includes geometric proxy InfinigenProxy_CliffLedge)
                int cliffsTarget = Mathf.Max(4, zone.cliffCount);
                int cliffsPlaced = 0;
                for (int a = 0; a < cliffsTarget * 28 && cliffsPlaced < cliffsTarget; a++)
                {
                    float x = NextRange(rng, zone.minX, zone.maxX);
                    float z = NextRange(rng, zone.minZ, zone.maxZ);
                    if (!PointAllowed(x, z, 4.0f, out var g, out var n, out _)) continue;
                    if (!InfinigenPlacementMask.Evaluate(g, n.y, cliffMask, out _)) continue;
                    string prefab = (a & 1) == 0 ? "InfinigenProxy_CliffLedge" : "CliffOutcrop";
                    float scale = NextRange(rng, 0.95f, 1.55f);
                    EmitRow(rows, occupied, ref seq, prefab, x, z, rng, scale, 3.5f);
                    cliffsPlaced++;
                }

                // Stage 2: Multi-species Boulders (nonliving_domain: allowed in snow, rock, meadow)
                int bouldersTarget = Mathf.Max(8, zone.rockCount);
                int bouldersPlaced = 0;
                for (int a = 0; a < bouldersTarget * 24 && bouldersPlaced < bouldersTarget; a++)
                {
                    var sp = boulderSpecies[a % boulderSpecies.Length];
                    float x = NextRange(rng, zone.minX, zone.maxX);
                    float z = NextRange(rng, zone.minZ, zone.maxZ);
                    if (!PointAllowed(x, z, sp.clr, out var g, out var n, out var b)) continue;
                    if (sp.noSnow && (b.Snow > 0.25f || b.GrassSum < 0.22f)) continue;
                    if (!InfinigenPlacementMask.Evaluate(g, n.y, sp.mask, out _)) continue;
                    string prefab = sp.prefabs[rng.Next(sp.prefabs.Length)];
                    EmitRow(rows, occupied, ref seq, prefab, x, z, rng, NextRange(rng, sp.minS, sp.maxS), sp.occ);
                    bouldersPlaced++;
                }

                // Stage 3: Multi-species Trees (forest.gin vs plain.gin vs mountain.gin density weighting)
                int treeTarget = Mathf.Max(8, zone.treeCount);
                int treesPlaced = 0;
                int zoneTreeStart = treePositions.Count;
                for (int a = 0; a < treeTarget * 36 && treesPlaced < treeTarget; a++)
                {
                    var sp = treeSpecs[a % treeSpecs.Length];
                    float x = NextRange(rng, zone.minX, zone.maxX);
                    float z = NextRange(rng, zone.minZ, zone.maxZ);
                    if (!PointAllowed(x, z, sp.Clearance, out var g, out var n, out var b)) continue;
                    bool isSnow = b.Snow > 0.28f;
                    if (!sp.AllowInSnow && isSnow) continue;
                    if (!isSnow && b.GrassSum < 0.22f) continue;

                    // Forest / mountain / plain modulation (0.11 vs 0.06 vs 0.02 density ratios in *.gin)
                    float biomeKeep = isSnow ? 0.35f : Mathf.Lerp(0.32f, 1.0f, Mathf.Clamp01(b.Forest * 1.3f + b.Meadow * 0.45f));
                    if (rng.NextDouble() > biomeKeep) continue;

                    if (!InfinigenPlacementMask.Evaluate(g, n.y, sp.Mask, out _)) continue;

                    if (sp.EdgeMaxDist > 0)
                    {
                        float dTree = NearestDist(new Vector2(x, z), treePositions, zoneTreeStart);
                        if (dTree > sp.EdgeMaxDist && rng.NextDouble() > 0.25) continue;
                    }

                    string prefab = sp.Prefabs[rng.Next(sp.Prefabs.Length)];
                    float scale = NextRange(rng, sp.MinScale, sp.MaxScale);
                    EmitRow(rows, occupied, ref seq, prefab, x, z, rng, scale, sp.OccupiedRadius);
                    var p2 = new Vector2(x, z);
                    treePositions.Add(p2);
                    if (sp.IsConifer) coniferPositions.Add(p2);
                    treesPlaced++;

                    if (!string.IsNullOrEmpty(sp.RootPrefab) && scale >= sp.MinScaleForRoots && rng.NextDouble() <= sp.RootChance)
                    {
                        float ryaw = NextRange(rng, 0f, 360f);
                        float rscale = Mathf.Clamp(scale * NextRange(rng, 0.72f, 0.96f), 0.75f, 1.35f);
                        float rx = x + Mathf.Cos(ryaw * Mathf.Deg2Rad) * 0.45f;
                        float rz = z + Mathf.Sin(ryaw * Mathf.Deg2Rad) * 0.45f;
                        rows.Add(FormattableString.Invariant($"valley-{seq++:000},{sp.RootPrefab},{rx:F2},{rz:F2},{ryaw:F0},{rscale:F2}"));
                    }
                }

                // Stage 4: Chopped trees / fallen logs / stumps / roots near forested stands
                int choppedTarget = Mathf.Max(4, zone.floraCount / 8);
                int choppedPlaced = 0;
                string[] choppedPrefabs = { "Log", "Stump", "ExposedRoots" };
                for (int a = 0; a < choppedTarget * 28 && choppedPlaced < choppedTarget; a++)
                {
                    float x = NextRange(rng, zone.minX, zone.maxX);
                    float z = NextRange(rng, zone.minZ, zone.maxZ);
                    if (!PointAllowed(x, z, 1.9f, out var g, out var n, out var b)) continue;
                    if (b.Snow > 0.22f || b.GrassSum < 0.20f) continue;
                    if (!InfinigenPlacementMask.Evaluate(g, n.y, choppedMask, out _)) continue;
                    float dTree = NearestDist(new Vector2(x, z), treePositions, zoneTreeStart);
                    if (dTree > 14f && rng.NextDouble() > 0.25) continue;
                    EmitRow(rows, occupied, ref seq, choppedPrefabs[rng.Next(choppedPrefabs.Length)], x, z, rng, NextRange(rng, 0.85f, 1.25f), 1.6f);
                    choppedPlaced++;
                }

                // Stage 5: Bushes (prefer forest edges: 2.5m..12m from Canopy Trees)
                int bushTarget = Mathf.Max(8, zone.floraCount / 3);
                int bushPlaced = 0;
                string[] bushPrefabsA = { "Shrub", "BerryBush" };
                string[] bushPrefabsB = { "AzaleaBush", "FloweringBush" };
                for (int a = 0; a < bushTarget * 24 && bushPlaced < bushTarget; a++)
                {
                    float x = NextRange(rng, zone.minX, zone.maxX);
                    float z = NextRange(rng, zone.minZ, zone.maxZ);
                    if (!PointAllowed(x, z, 1.65f, out var g, out var n, out var b)) continue;
                    if (b.Snow > 0.22f || b.GrassSum < 0.25f) continue;
                    var mask = (a & 1) == 0 ? bushMaskA : bushMaskB;
                    if (!InfinigenPlacementMask.Evaluate(g, n.y, mask, out _)) continue;
                    float dTree = NearestDist(new Vector2(x, z), treePositions, zoneTreeStart);
                    if (dTree < 2.2f || (dTree > 13f && rng.NextDouble() > 0.22)) continue;
                    string[] pool = (a & 1) == 0 ? bushPrefabsA : bushPrefabsB;
                    EmitRow(rows, occupied, ref seq, pool[rng.Next(pool.Length)], x, z, rng, NextRange(rng, 0.85f, 1.28f), 1.4f);
                    bushPlaced++;
                }

                // Stage 6: Ferns (prereq = trees: thrive in shaded canopy understory within 9.5m of trees)
                int fernTarget = Mathf.Max(6, zone.floraCount / 4);
                int fernPlaced = 0;
                for (int a = 0; a < fernTarget * 28 && fernPlaced < fernTarget; a++)
                {
                    float x = NextRange(rng, zone.minX, zone.maxX);
                    float z = NextRange(rng, zone.minZ, zone.maxZ);
                    if (!PointAllowed(x, z, 1.45f, out var g, out var n, out var b)) continue;
                    if (b.Snow > 0.18f || b.GrassSum < 0.25f) continue;
                    float dTree = NearestDist(new Vector2(x, z), treePositions, zoneTreeStart);
                    if (dTree > 10.0f) continue;
                    if (!InfinigenPlacementMask.Evaluate(g, n.y, fernMask, out float tScalar)) continue;
                    float scale = NextRange(rng, 0.85f, 1.25f) * Mathf.Lerp(0.75f, 1.15f, tScalar);
                    EmitRow(rows, occupied, ref seq, "WoodlandFern", x, z, rng, scale, 1.25f);
                    fernPlaced++;
                }

                // Stage 7: Monocots (tall reed/sedge geometric proxy InfinigenProxy_Monocot)
                int monocotTarget = Mathf.Max(4, zone.floraCount / 6);
                int monocotPlaced = 0;
                for (int a = 0; a < monocotTarget * 28 && monocotPlaced < monocotTarget; a++)
                {
                    float x = NextRange(rng, zone.minX, zone.maxX);
                    float z = NextRange(rng, zone.minZ, zone.maxZ);
                    if (!PointAllowed(x, z, 1.35f, out var g, out var n, out var b)) continue;
                    if (b.Snow > 0.16f || b.GrassSum < 0.24f) continue;
                    if (!InfinigenPlacementMask.Evaluate(g, n.y, monocotMask, out _)) continue;
                    EmitRow(rows, occupied, ref seq, "InfinigenProxy_Monocot", x, z, rng, NextRange(rng, 0.85f, 1.35f), 1.1f);
                    monocotPlaced++;
                }

                // Stage 8: Decorative broadleaf herbs (InfinigenProxy_BroadleafHerb)
                int herbTarget = Mathf.Max(4, zone.floraCount / 6);
                int herbPlaced = 0;
                for (int a = 0; a < herbTarget * 28 && herbPlaced < herbTarget; a++)
                {
                    float x = NextRange(rng, zone.minX, zone.maxX);
                    float z = NextRange(rng, zone.minZ, zone.maxZ);
                    if (!PointAllowed(x, z, 1.25f, out var g, out var n, out var b)) continue;
                    if (b.Snow > 0.16f || b.GrassSum < 0.24f) continue;
                    if (!InfinigenPlacementMask.Evaluate(g, n.y, herbMask, out float tScalar)) continue;
                    float scale = NextRange(rng, 0.85f, 1.30f) * Mathf.Lerp(0.8f, 1.15f, tScalar);
                    EmitRow(rows, occupied, ref seq, "InfinigenProxy_BroadleafHerb", x, z, rng, scale, 1.0f);
                    herbPlaced++;
                }

                // Stage 9: Mushrooms (prereq = trees: strictly under tree shade <= 7m)
                int mushTarget = Mathf.Max(3, zone.floraCount / 10);
                int mushPlaced = 0;
                for (int a = 0; a < mushTarget * 32 && mushPlaced < mushTarget; a++)
                {
                    float x = NextRange(rng, zone.minX, zone.maxX);
                    float z = NextRange(rng, zone.minZ, zone.maxZ);
                    if (!PointAllowed(x, z, 1.1f, out var g, out var n, out var b)) continue;
                    if (b.Snow > 0.16f || b.GrassSum < 0.20f) continue;
                    if (NearestDist(new Vector2(x, z), treePositions, zoneTreeStart) > 7.5f) continue;
                    if (!InfinigenPlacementMask.Evaluate(g, n.y, mushroomMask, out _)) continue;
                    EmitRow(rows, occupied, ref seq, "MushroomCluster", x, z, rng, NextRange(rng, 0.85f, 1.25f), 0.9f);
                    mushPlaced++;
                }

                // Stage 10: Pinecones (InfinigenProxy_Pinecone: strictly beneath conifers <= 7.5m)
                int coneTarget = Mathf.Max(3, zone.floraCount / 9);
                int conePlaced = 0;
                for (int a = 0; a < coneTarget * 36 && conePlaced < coneTarget; a++)
                {
                    if (coniferPositions.Count == 0) break;
                    Vector2 hostPine = coniferPositions[rng.Next(coniferPositions.Count)];
                    if (hostPine.x < zone.minX || hostPine.x > zone.maxX || hostPine.y < zone.minZ || hostPine.y > zone.maxZ)
                        continue;
                    float ang = NextRange(rng, 0f, Mathf.PI * 2f);
                    float rad = NextRange(rng, 1.2f, 7.0f);
                    float x = hostPine.x + Mathf.Cos(ang) * rad;
                    float z = hostPine.y + Mathf.Sin(ang) * rad;
                    if (!PointAllowed(x, z, 0.9f, out var g, out var n, out _)) continue;
                    if (!InfinigenPlacementMask.Evaluate(g, n.y, pineconeMask, out _)) continue;
                    EmitRow(rows, occupied, ref seq, "InfinigenProxy_Pinecone", x, z, rng, NextRange(rng, 0.85f, 1.25f), 0.7f);
                    conePlaced++;
                }
            }

            return rows;
        }

        private static void EmitRow(
            List<string> rows, List<(Vector2 pos, float radius)> occupied, ref int seq,
            string prefab, float x, float z, System.Random rng, float scale, float occupiedRadius)
        {
            float yaw = NextRange(rng, 0f, 360f);
            rows.Add(FormattableString.Invariant($"valley-{seq++:000},{prefab},{x:F2},{z:F2},{yaw:F0},{scale:F2}"));
            occupied.Add((new Vector2(x, z), occupiedRadius));
        }

        private static float NextRange(System.Random rng, float min, float max) =>
            (float)(min + rng.NextDouble() * Math.Max(0.0001f, max - min));

        private static float NearestDist(Vector2 pt, List<Vector2> list, int preferredStartIdx = 0)
        {
            float bestSq = float.MaxValue;
            int start = Mathf.Max(0, preferredStartIdx - 24);
            for (int i = start; i < list.Count; i++)
            {
                float dSq = (pt - list[i]).sqrMagnitude;
                if (dSq < bestSq) bestSq = dSq;
            }
            return bestSq < float.MaxValue ? Mathf.Sqrt(bestSq) : float.MaxValue;
        }
    }
}
