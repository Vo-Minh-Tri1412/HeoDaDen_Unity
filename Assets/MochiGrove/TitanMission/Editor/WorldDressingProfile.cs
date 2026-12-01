using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace MochiGrove.TitanMission.Editor
{
    /// <summary>Data-driven placement profile replacing hardcoded tree/foliage lists for map dressing.</summary>
    [CreateAssetMenu(menuName = "MochiGrove/The Blue/World Dressing Profile")]
    public sealed class WorldDressingProfile : ScriptableObject
    {
        public int seed = 40042026;
        public float minClearanceFromSpawn = 16f;
        public float reservedZoneRadius = 6.5f;
        public float maxSlopeCosine = 0.78f;

        public WorldDressingCategory[] treeCategories = Array.Empty<WorldDressingCategory>();
        public WorldDressingCategory[] rockCategories = Array.Empty<WorldDressingCategory>();
        public WorldDressingCategory[] cliffCategories = Array.Empty<WorldDressingCategory>();
        public WorldDressingCategory[] floraCategories = Array.Empty<WorldDressingCategory>();
        public WorldDressingZone[] zones = Array.Empty<WorldDressingZone>();

        public List<string> BuildPlacementCsv(
            IReadOnlyList<string> preservedRows,
            IReadOnlyList<Vector2> reservedZones,
            Func<Vector2, Vector3> sampleGround,
            Func<Vector3, bool> inWorld,
            Func<Vector3, bool> inChannel,
            Func<Vector2, WorldBiomeWeights> sampleBiome = null)
        {
            var rows = new List<string>(preservedRows);
            var occupied = new List<(Vector2 pos, float radius)>();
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
            foreach (var zone in zones)
            {
                PlaceBatch(zone, zone.treeCount, treeCategories, allowRoots: true, rng, ref seq, rows, occupied,
                    reservedZones, sampleGround, inWorld, inChannel, sampleBiome);
                PlaceBatch(zone, zone.cliffCount, cliffCategories, allowRoots: false, rng, ref seq, rows, occupied,
                    reservedZones, sampleGround, inWorld, inChannel, sampleBiome);
                PlaceBatch(zone, zone.rockCount, rockCategories, allowRoots: false, rng, ref seq, rows, occupied,
                    reservedZones, sampleGround, inWorld, inChannel, sampleBiome);
                PlaceBatch(zone, zone.floraCount, floraCategories, allowRoots: false, rng, ref seq, rows, occupied,
                    reservedZones, sampleGround, inWorld, inChannel, sampleBiome);
            }
            return rows;
        }

        private void PlaceBatch(
            WorldDressingZone zone,
            int targetCount,
            WorldDressingCategory[] categories,
            bool allowRoots,
            System.Random rng,
            ref int seq,
            List<string> rows,
            List<(Vector2 pos, float radius)> occupied,
            IReadOnlyList<Vector2> reservedZones,
            Func<Vector2, Vector3> sampleGround,
            Func<Vector3, bool> inWorld,
            Func<Vector3, bool> inChannel,
            Func<Vector2, WorldBiomeWeights> sampleBiome)
        {
            if (targetCount <= 0 || categories == null || categories.Length == 0) return;
            bool anyValid = categories.Any(c => c != null && c.prefabNames != null && c.prefabNames.Length > 0 && c.weight > 0f);
            if (!anyValid) return;

            int placed = 0;
            int maxAttempts = targetCount * 16;
            for (int attempt = 0; attempt < maxAttempts && placed < targetCount; attempt++)
            {
                float x = (float)(zone.minX + rng.NextDouble() * (zone.maxX - zone.minX));
                float z = (float)(zone.minZ + rng.NextDouble() * (zone.maxZ - zone.minZ));

                WorldDressingCategory cat;
                if (sampleBiome != null)
                {
                    var biome = sampleBiome(new Vector2(x, z));
                    cat = PickCategoryForBiome(categories, biome, rng);
                }
                else
                {
                    cat = PickCategory(categories, rng);
                }
                if (cat == null) continue;

                float slopeLimit = cat.minSlopeCosine > 0f ? cat.minSlopeCosine : maxSlopeCosine;
                if (!CanPlace(x, z, cat.clearance, slopeLimit, occupied, reservedZones, sampleGround, inWorld, inChannel))
                    continue;

                string prefabName = cat.prefabNames[rng.Next(cat.prefabNames.Length)];
                float yaw = (float)(rng.NextDouble() * 360.0);
                float scale = (float)(cat.minScale + rng.NextDouble() * Math.Max(0.01f, cat.maxScale - cat.minScale));
                rows.Add(FormattableString.Invariant($"valley-{seq++:000},{prefabName},{x:F2},{z:F2},{yaw:F0},{scale:F2}"));
                occupied.Add((new Vector2(x, z), cat.occupiedRadius));
                placed++;

                if (allowRoots && !string.IsNullOrEmpty(cat.rootPrefabName) &&
                    scale >= cat.minScaleForRoots && rng.NextDouble() <= cat.rootChance)
                {
                    float rootYaw = (float)(rng.NextDouble() * 360.0);
                    float rootScale = Mathf.Clamp(scale * (0.72f + (float)rng.NextDouble() * 0.25f), 0.7f, 1.35f);
                    float rx = x + Mathf.Cos(rootYaw * Mathf.Deg2Rad) * 0.45f;
                    float rz = z + Mathf.Sin(rootYaw * Mathf.Deg2Rad) * 0.45f;
                    rows.Add(FormattableString.Invariant($"valley-{seq++:000},{cat.rootPrefabName},{rx:F2},{rz:F2},{rootYaw:F0},{rootScale:F2}"));
                }

                if (allowRoots && cat.companionPrefabs != null && cat.companionPrefabs.Length > 0 && cat.maxCompanions > 0)
                {
                    int compTarget = rng.Next(cat.minCompanions, cat.maxCompanions + 1);
                    for (int c = 0; c < compTarget; c++)
                    {
                        float ang = (float)(rng.NextDouble() * Math.PI * 2.0);
                        float dist = 1.65f + (float)rng.NextDouble() * 2.65f;
                        float cx = x + Mathf.Cos(ang) * dist;
                        float cz = z + Mathf.Sin(ang) * dist;
                        string compPrefab = cat.companionPrefabs[rng.Next(cat.companionPrefabs.Length)];
                        if (sampleBiome != null)
                        {
                            var cb = sampleBiome(new Vector2(cx, cz));
                            bool isRock = compPrefab.IndexOf("Boulder", StringComparison.OrdinalIgnoreCase) >= 0;
                            if (!isRock && (cb.Snow > 0.25f || cb.GrassSum < 0.28f)) continue;
                        }
                        if (!CanPlace(cx, cz, 1.35f, maxSlopeCosine, occupied, reservedZones, sampleGround, inWorld, inChannel))
                            continue;
                        float compYaw = (float)(rng.NextDouble() * 360.0);
                        float compScale = 0.80f + (float)rng.NextDouble() * 0.45f;
                        rows.Add(FormattableString.Invariant($"valley-{seq++:000},{compPrefab},{cx:F2},{cz:F2},{compYaw:F0},{compScale:F2}"));
                        occupied.Add((new Vector2(cx, cz), 1.35f));
                    }
                }
            }
        }

        private static bool CategoryAllowedInBiome(WorldDressingCategory cat, WorldBiomeWeights biome)
        {
            if (cat == null || cat.prefabNames == null || cat.prefabNames.Length == 0 || cat.weight <= 0f) return false;
            bool isSnow = biome.Snow > 0.32f;
            bool isBarren = !isSnow && biome.GrassSum < 0.25f;
            if (cat.requireSnow && !isSnow) return false;
            if (!cat.allowInSnow && isSnow) return false;
            if (!cat.allowInBarren && isBarren) return false;
            return true;
        }

        private static WorldDressingCategory PickCategoryForBiome(WorldDressingCategory[] categories, WorldBiomeWeights biome, System.Random rng)
        {
            float totalWeight = 0f;
            foreach (var c in categories)
                if (CategoryAllowedInBiome(c, biome)) totalWeight += c.weight;
            if (totalWeight <= 0f) return null;

            double roll = rng.NextDouble() * totalWeight;
            double acc = 0;
            foreach (var c in categories)
            {
                if (!CategoryAllowedInBiome(c, biome)) continue;
                acc += c.weight;
                if (roll <= acc) return c;
            }
            return null;
        }

        private static WorldDressingCategory PickCategory(WorldDressingCategory[] categories, System.Random rng)
        {
            float totalWeight = 0f;
            foreach (var c in categories)
                if (c != null && c.prefabNames != null && c.prefabNames.Length > 0 && c.weight > 0f)
                    totalWeight += c.weight;
            if (totalWeight <= 0f) return null;

            double roll = rng.NextDouble() * totalWeight;
            double acc = 0;
            foreach (var c in categories)
            {
                if (c == null || c.prefabNames == null || c.prefabNames.Length == 0 || c.weight <= 0f) continue;
                acc += c.weight;
                if (roll <= acc) return c;
            }
            return categories.FirstOrDefault(c => c != null && c.prefabNames != null && c.prefabNames.Length > 0);
        }

        private bool CanPlace(
            float x,
            float z,
            float clearance,
            float slopeCosine,
            List<(Vector2 pos, float radius)> occupied,
            IReadOnlyList<Vector2> reservedZones,
            Func<Vector2, Vector3> sampleGround,
            Func<Vector3, bool> inWorld,
            Func<Vector3, bool> inChannel)
        {
            var pt2 = new Vector2(x, z);
            if (Vector2.Distance(pt2, new Vector2(2080f, 4786f)) < minClearanceFromSpawn) return false;
            if (reservedZones != null)
            {
                for (int i = 0; i < reservedZones.Count; i++)
                    if (Vector2.Distance(pt2, reservedZones[i]) < reservedZoneRadius) return false;
            }
            for (int i = 0; i < occupied.Count; i++)
                if (Vector2.Distance(pt2, occupied[i].pos) < Math.Max(clearance, occupied[i].radius)) return false;

            Vector3 probe = new Vector3(x, 0f, z);
            if (!inWorld(probe)) return false;
            Vector3 ground = sampleGround(pt2);
            if (inChannel != null && inChannel(ground)) return false;

            float dx = sampleGround(new Vector2(x + 1f, z)).y - sampleGround(new Vector2(x - 1f, z)).y;
            float dz = sampleGround(new Vector2(x, z + 1f)).y - sampleGround(new Vector2(x, z - 1f)).y;
            Vector3 normal = new Vector3(-dx, 2f, -dz).normalized;
            return normal.y >= slopeCosine;
        }
    }
}
