using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.World.Runtime.Ecosystem
{
    /// <summary>Ground and biome information the scatter reads. Implemented over terrain + source rasters.</summary>
    public interface IEcosystemField
    {
        float Height(float x, float z);
        Vector3 Normal(float x, float z);
        /// <summary>0 = open biome, 1 = forest biome, from the regional masks.</summary>
        float ForestBiome(float x, float z);
        /// <summary>Distance in metres to the nearest trail centre line (float.PositiveInfinity if none).</summary>
        float TrailDistance(float x, float z);
        /// <summary>0 = dry ridge, 1 = moist hollow (topographic wetness proxy).</summary>
        float Moisture(float x, float z);
        /// <summary>Signed north exposure, signed hollow position, and moisture in [0,1].</summary>
        EcosystemTopography Topography(float x, float z) => new EcosystemTopography(0, 0, Moisture(x, z));
        /// <summary>0..1 weight of a named biome surface (Forest, Meadow, Snow, Tundra, Rock...).</summary>
        float Surface(string surfaceId, float x, float z);
    }

    public readonly struct EcosystemPlacement
    {
        public readonly int Layer;
        public readonly int Species;
        public readonly uint VariantSeed;
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;
        public readonly float Scale;
        public readonly float Sink;
        /// <summary>Horizontal scale relative to <see cref="Scale"/> (1 = uniform).</summary>
        public readonly float Width;

        public EcosystemPlacement(int layer, int species, uint variantSeed, Vector3 position, Quaternion rotation, float scale, float sink,
            float width = 1f)
        {
            Layer = layer; Species = species; VariantSeed = variantSeed;
            Position = position; Rotation = rotation; Scale = scale; Sink = sink; Width = width;
        }
    }

    /// <summary>
    /// Deterministic, rule-based ecosystem placement (density-map style, as used for large open-world foliage).
    /// For each layer: density = base density x habitat(stand) x slope x cluster x shade, sampled with jittered
    /// candidates and rejected against same-layer spacing and earlier solid footprints.
    /// Randomness is keyed per layer and per grid cell, so editing one layer never reshuffles the others.
    /// </summary>
    public sealed class EcosystemScatter
    {
        private readonly EcosystemProfile profile;
        private readonly IEcosystemField field;
        private readonly int seed;
        private readonly Vector2 noiseOffset;
        private readonly string[] profileSurfaces;
        private readonly bool usesTopography;
        private SpatialHash solids = new SpatialHash(4f);
        private SpatialHash crowns = new SpatialHash(6f);
        private readonly Dictionary<string, SpatialHash> byLayer = new Dictionary<string, SpatialHash>(StringComparer.Ordinal);
        private readonly Dictionary<EcosystemLayer, string[]> gates = new Dictionary<EcosystemLayer, string[]>();

        public EcosystemScatter(EcosystemProfile profile, IEcosystemField field, int seed)
        {
            this.profile = profile ? profile : throw new ArgumentNullException(nameof(profile));
            this.field = field ?? throw new ArgumentNullException(nameof(field));
            this.seed = seed;
            profile.Validate();
            profileSurfaces = SplitSurfaces(profile.RequiredSurfaces);
            var stands = profile.Stands;
            usesTopography = stands.shadedAspectInfluence > 0 || stands.hollowInfluence > 0 || stands.moistureInfluence > 0;
            foreach (var layer in profile.Layers)
                gates[layer] = SplitSurfaces(string.IsNullOrWhiteSpace(layer.requiredSurfaces) ? profile.RequiredSurfaces : layer.requiredSurfaces);
            var random = new Rng(Hash(seed, 0x5EED, 0, 0));
            noiseOffset = new Vector2(random.Range(-5000f, 5000f), random.Range(-5000f, 5000f));
        }

        /// <summary>0 = open ground, 1 = closed forest. Used by both placement and terrain painting.</summary>
        public float Forestness(float x, float z)
        {
            var stands = profile.Stands;
            float n = Fbm(x / stands.patchScaleMetres + noiseOffset.x, z / stands.patchScaleMetres + noiseOffset.y, stands.octaves);
            float s = n + (field.ForestBiome(x, z) - 0.5f) * stands.biomeInfluence + stands.forestBias;
            if (usesTopography)
            {
                var topo = field.Topography(x, z);
                s += topo.NorthExposure * stands.shadedAspectInfluence + topo.Hollow * stands.hollowInfluence
                    + (topo.Moisture - 0.5f) * stands.moistureInfluence;
            }
            float forest = SmoothStep(0.5f - stands.edgeSoftness, 0.5f + stands.edgeSoftness, s);
            float trail = field.TrailDistance(x, z);
            return forest * SmoothStep(stands.trailClearingMetres, stands.trailClearingMetres + stands.trailClearingFeatherMetres, trail);
        }

        public float CanopyCoverage(float x, float z) => crowns.Coverage(x, z);

        public float ExpectedCanopy(float x, float z) => BiomeWeight(profileSurfaces, x, z) * Forestness(x, z);

        public bool HasSolidFootprint(float x, float z, float clearance) => solids.AnyWithin(x, z, clearance, 1f);

        public static void Habitat(float forestness, out float interior, out float edge, out float open)
        {
            interior = SmoothStep(0.55f, 0.92f, forestness);
            open = 1f - SmoothStep(0.08f, 0.45f, forestness);
            edge = Mathf.Max(0f, 1f - interior - open);
        }

        /// <param name="core">Area where every layer is populated.</param>
        /// <param name="margin">Larger area where only layers with includeMargin are populated.</param>
        public List<EcosystemPlacement> Generate(Rect core, Rect margin)
        {
            var result = new List<EcosystemPlacement>();
            solids = new SpatialHash(4f);
            crowns = new SpatialHash(6f);
            byLayer.Clear();
            var layers = profile.Layers;
            for (int layerIndex = 0; layerIndex < layers.Count; layerIndex++)
            {
                var layer = layers[layerIndex];
                if (layer.renderMode != EcosystemRenderMode.Instances) continue;
                var area = layer.includeMargin ? margin : core;
                var own = new SpatialHash(Mathf.Max(layer.minSpacing, 0.5f));
                var placed = new SpatialHash(4f);
                byLayer[layer.Id] = placed;
                byLayer.TryGetValue(layer.nearLayer ?? "", out var parentLayer);
                float cell = layer.minSpacing;
                float expected = layer.densityPer100m2 / 100f * cell * cell;
                // Subdivide dense placement grids. Sparse layers already leave most cells empty.
                if (expected >= 0.45f)
                {
                    cell *= 0.5f;
                    expected *= 0.25f;
                }
                if (expected <= 0) continue;
                int candidates = Mathf.Max(1, Mathf.CeilToInt(expected));
                float acceptance = expected / candidates;
                float totalWeight = 0;
                foreach (var entry in layer.species) totalWeight += entry.weight;
                var clusterOffset = ClusterOffset(layerIndex);
                int cellsX = Mathf.CeilToInt(area.width / cell), cellsZ = Mathf.CeilToInt(area.height / cell);
                int originX = Mathf.FloorToInt(area.xMin / cell), originZ = Mathf.FloorToInt(area.yMin / cell);

                for (int cz = 0; cz <= cellsZ; cz++)
                for (int cx = 0; cx <= cellsX; cx++)
                {
                    var rng = new Rng(Hash(seed, layerIndex + 1, originX + cx, originZ + cz));
                    for (int k = 0; k < candidates; k++)
                    {
                        float x = (originX + cx + rng.Value()) * cell;
                        float z = (originZ + cz + rng.Value()) * cell;
                        float roll = rng.Value();
                        float yaw = rng.Value() * 360f;
                        float scaleRoll = rng.Value();
                        float sinkRoll = rng.Value();
                        float speciesRoll = rng.Value() * totalWeight;
                        uint variant = rng.NextUInt();
                        uint shape = rng.NextUInt();
                        if (roll >= acceptance || !area.Contains(new Vector2(x, z))) continue;

                        float probability = acceptance * Suitability(layer, x, z, clusterOffset, crowns);
                        if (roll >= probability) continue;
                        if (own.AnyWithin(x, z, layer.minSpacing, 0f)) continue;
                        if (!layer.ignoreFootprints && solids.AnyWithin(x, z, layer.footprintRadius, 1f)) continue;
                        if (layer.faceAwayFromNear && parentLayer != null &&
                            parentLayer.Nearest(x, z, layer.nearDistance.y, out var parent))
                            yaw = Mathf.Atan2(x - parent.x, z - parent.y) * Mathf.Rad2Deg + (yaw - 180f) * 0.12f;

                        int speciesIndex = 0;
                        for (float acc = 0; speciesIndex < layer.species.Count - 1; speciesIndex++)
                        {
                            acc += layer.species[speciesIndex].weight;
                            if (speciesRoll < acc) break;
                        }
                        float scale = Mathf.Lerp(layer.scaleRange.x, layer.scaleRange.y, scaleRoll);
                        var normal = field.Normal(x, z);
                        var up = Vector3.Slerp(Vector3.up, normal, layer.alignToSlope);
                        var rotation = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, yaw, 0);
                        if (layer.leanDegrees > 0)
                        {
                            float leanAngle = (shape & 0xFFFF) / 65535f * Mathf.PI * 2f;
                            float leanAmount = ((shape >> 16) & 0xFF) / 255f;
                            var axis = new Vector3(Mathf.Cos(leanAngle), 0, Mathf.Sin(leanAngle));
                            rotation = Quaternion.AngleAxis(layer.leanDegrees * leanAmount * leanAmount, axis) * rotation;
                        }
                        float width = 1f + ((shape >> 24) / 255f - 0.5f) * 2f * layer.crownSpread;
                        var position = new Vector3(x, field.Height(x, z), z);
                        float sink = Mathf.Lerp(layer.sinkFraction.x, layer.sinkFraction.y, sinkRoll);
                        result.Add(new EcosystemPlacement(layerIndex, speciesIndex, variant, position, rotation, scale, sink, width));
                        own.Add(x, z, 0f);
                        placed.Add(x, z, 0f);
                        if (layer.footprintRadius > 0) solids.Add(x, z, layer.footprintRadius * scale);
                        if (layer.crownRadius > 0) crowns.Add(x, z, layer.crownRadius * scale * width);
                    }
                }
            }
            return result;
        }

        /// <summary>
        /// Instances per square metre for a TerrainDetail layer, after <see cref="Generate"/> has placed the layers
        /// that cast shade or occupy ground. Zero inside solid footprints (trunks, rocks).
        /// </summary>
        public float DetailDensity(int layerIndex, float x, float z)
        {
            var layer = profile.Layers[layerIndex];
            if (!layer.ignoreFootprints && solids.AnyWithin(x, z, layer.footprintRadius, 1f)) return 0f;
            return layer.densityPer100m2 / 100f * Suitability(layer, x, z, ClusterOffset(layerIndex), crowns);
        }

        /// <summary>0..1 closeness to the nearest placed instance of a layer within radius (1 = on it).</summary>
        public float Proximity(string layerId, float x, float z, float radius)
        {
            if (!byLayer.TryGetValue(layerId, out var hash) || !hash.Nearest(x, z, radius, out var p)) return 0f;
            return 1f - Vector2.Distance(p, new Vector2(x, z)) / radius;
        }

        /// <summary>
        /// Biome membership of a layer at a point: smooth step on the summed source masks, so an ecosystem is fully
        /// present where its biome dominates and fades out across the transition into the neighbouring one.
        /// </summary>
        public float Gate(EcosystemLayer layer, float x, float z)
        {
            return BiomeWeight(gates[layer], x, z);
        }

        private float BiomeWeight(string[] surfaces, float x, float z)
        {
            if (surfaces.Length == 0) return 1f;
            float sum = 0;
            foreach (string id in surfaces) sum += field.Surface(id, x, z);
            var blend = profile.BiomeBlendRange;
            return SmoothStep(blend.x, blend.y, sum);
        }

        private static string[] SplitSurfaces(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return Array.Empty<string>();
            var parts = value.Split(',');
            var result = new List<string>(parts.Length);
            foreach (string part in parts)
                if (part.Trim().Length > 0) result.Add(part.Trim());
            return result.ToArray();
        }

        private Vector2 ClusterOffset(int layerIndex) =>
            new Vector2((layerIndex + 1) * 173.31f, (layerIndex + 1) * -91.7f) + noiseOffset;

        private float Suitability(EcosystemLayer layer, float x, float z, Vector2 clusterOffset, SpatialHash crowns)
        {
            float gate = Gate(layer, x, z);
            if (gate <= 0.001f) return 0;
            float trail = field.TrailDistance(x, z);
            if (trail < layer.trailClearanceMetres) return 0;
            var normal = field.Normal(x, z);
            float slope = Vector3.Angle(Vector3.up, normal);
            if (slope < layer.slopeDegrees.x || slope > layer.slopeDegrees.y) return 0;
            float slopeFade = SmoothStep(layer.slopeDegrees.y, layer.slopeDegrees.y - 4f, slope);

            float forest = Forestness(x, z);
            float habitatPosition = forest + layer.habitatOffset * 4f * forest * (1f - forest);
            Habitat(Mathf.Clamp01(habitatPosition), out float interior, out float edge, out float open);
            float habitat = layer.forestInterior * interior + layer.forestEdge * edge + layer.openGround * open;
            if (habitat <= 0) return 0;

            float cluster = 1;
            if (layer.clusterScaleMetres > 0 && layer.clusterStrength > 0)
            {
                float n = Mathf.PerlinNoise(x / layer.clusterScaleMetres + clusterOffset.x, z / layer.clusterScaleMetres + clusterOffset.y);
                cluster = Mathf.Lerp(1f, SmoothStep(layer.clusterThreshold, Mathf.Min(0.85f, layer.clusterThreshold + 0.3f), n) * 2f, layer.clusterStrength);
            }

            float shadeFactor = 1;
            if (Mathf.Abs(layer.shadeAffinity) > 0.001f)
            {
                float shade = crowns.Coverage(x, z);
                shadeFactor = layer.shadeAffinity > 0
                    ? Mathf.Lerp(1f, shade * 1.6f, layer.shadeAffinity)
                    : Mathf.Lerp(1f, 1f - shade, -layer.shadeAffinity);
            }
            float moistureFactor = 1;
            if (Mathf.Abs(layer.moistureAffinity) > 0.001f)
            {
                float moisture = field.Moisture(x, z);
                moistureFactor = layer.moistureAffinity > 0
                    ? Mathf.Lerp(1f, moisture * 1.7f, layer.moistureAffinity)
                    : Mathf.Lerp(1f, (1f - moisture) * 1.7f, -layer.moistureAffinity);
            }

            float ridge = layer.ridgeAffinity > 0
                ? Mathf.Lerp(1f, 0.6f - field.Topography(x, z).Hollow * 0.6f, layer.ridgeAffinity)
                : 1f;
            float association = 1;
            if (layer.nearStrength > 0 && !string.IsNullOrEmpty(layer.nearLayer) && byLayer.TryGetValue(layer.nearLayer, out var near))
            {
                bool inside = near.Nearest(x, z, layer.nearDistance.y, out var p) &&
                              Vector2.Distance(p, new Vector2(x, z)) >= layer.nearDistance.x;
                association = inside ? 1f + layer.nearStrength : 1f - layer.nearStrength;
            }

            float trailEdge = 1;
            if (layer.trailEdgeAffinity > 0 && !float.IsInfinity(trail))
            {
                float band = 1f - SmoothStep(layer.trailClearanceMetres + 1f, layer.trailClearanceMetres + 6f, trail);
                trailEdge = 1f + layer.trailEdgeAffinity * 3f * band;
            }
            return Mathf.Clamp01(gate * habitat * slopeFade * cluster * shadeFactor * moistureFactor * ridge * association * trailEdge);
        }

        private static float Fbm(float x, float z, int octaves)
        {
            float sum = 0, amplitude = 0.5f, norm = 0, frequency = 1;
            for (int i = 0; i < octaves; i++)
            {
                sum += amplitude * Mathf.PerlinNoise(x * frequency + i * 31.7f, z * frequency - i * 17.3f);
                norm += amplitude;
                amplitude *= 0.5f;
                frequency *= 2.03f;
            }
            return sum / norm;
        }

        public static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static ulong Hash(int a, int b, int c, int d)
        {
            unchecked
            {
                ulong h = 0x9E3779B97F4A7C15UL;
                h = Mix(h ^ (uint)a); h = Mix(h ^ ((ulong)(uint)b << 1));
                h = Mix(h ^ ((ulong)(uint)c << 2)); h = Mix(h ^ ((ulong)(uint)d << 3));
                return h == 0 ? 1UL : h;
            }
        }

        private static ulong Mix(ulong z)
        {
            unchecked
            {
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        private struct Rng
        {
            private ulong state;
            public Rng(ulong seed) { state = seed; }

            public uint NextUInt()
            {
                unchecked
                {
                    state ^= state >> 12; state ^= state << 25; state ^= state >> 27;
                    return (uint)((state * 0x2545F4914F6CDD1DUL) >> 32);
                }
            }

            public float Value() => (NextUInt() >> 8) * (1f / 16777216f);
            public float Range(float min, float max) => min + (max - min) * Value();
        }

        /// <summary>Uniform grid of circles (position + radius).</summary>
        private sealed class SpatialHash
        {
            private readonly float cellSize;
            private readonly Dictionary<long, List<Vector3>> cells = new Dictionary<long, List<Vector3>>();
            private float maxRadius;

            public SpatialHash(float cellSize) { this.cellSize = cellSize; }

            public void Add(float x, float z, float radius)
            {
                long key = Key(Mathf.FloorToInt(x / cellSize), Mathf.FloorToInt(z / cellSize));
                if (!cells.TryGetValue(key, out var list)) cells.Add(key, list = new List<Vector3>(4));
                list.Add(new Vector3(x, radius, z));
                maxRadius = Mathf.Max(maxRadius, radius);
            }

            /// <summary>True if any stored circle lies closer than distance + radiusWeight * storedRadius.</summary>
            public bool AnyWithin(float x, float z, float distance, float radiusWeight)
            {
                float reach = distance + radiusWeight * maxRadius;
                if (reach <= 0 || cells.Count == 0) return false;
                int x0 = Mathf.FloorToInt((x - reach) / cellSize), x1 = Mathf.FloorToInt((x + reach) / cellSize);
                int z0 = Mathf.FloorToInt((z - reach) / cellSize), z1 = Mathf.FloorToInt((z + reach) / cellSize);
                for (int cz = z0; cz <= z1; cz++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    if (!cells.TryGetValue(Key(cx, cz), out var list)) continue;
                    foreach (var p in list)
                    {
                        float limit = distance + radiusWeight * p.y;
                        float dx = p.x - x, dz = p.z - z;
                        if (dx * dx + dz * dz < limit * limit) return true;
                    }
                }
                return false;
            }

            public bool Nearest(float x, float z, float maxDistance, out Vector2 nearest)
            {
                nearest = default;
                if (cells.Count == 0 || maxDistance <= 0) return false;
                float best = maxDistance * maxDistance;
                bool found = false;
                int x0 = Mathf.FloorToInt((x - maxDistance) / cellSize), x1 = Mathf.FloorToInt((x + maxDistance) / cellSize);
                int z0 = Mathf.FloorToInt((z - maxDistance) / cellSize), z1 = Mathf.FloorToInt((z + maxDistance) / cellSize);
                for (int cz = z0; cz <= z1; cz++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    if (!cells.TryGetValue(Key(cx, cz), out var list)) continue;
                    foreach (var p in list)
                    {
                        float dx = p.x - x, dz = p.z - z, d = dx * dx + dz * dz;
                        if (d < best) { best = d; nearest = new Vector2(p.x, p.z); found = true; }
                    }
                }
                return found;
            }

            /// <summary>0..1 coverage under stored crowns (1 at a trunk, 0 outside every crown).</summary>
            public float Coverage(float x, float z)
            {
                if (cells.Count == 0) return 0;
                float reach = maxRadius, uncovered = 1f;
                int x0 = Mathf.FloorToInt((x - reach) / cellSize), x1 = Mathf.FloorToInt((x + reach) / cellSize);
                int z0 = Mathf.FloorToInt((z - reach) / cellSize), z1 = Mathf.FloorToInt((z + reach) / cellSize);
                for (int cz = z0; cz <= z1; cz++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    if (!cells.TryGetValue(Key(cx, cz), out var list)) continue;
                    foreach (var p in list)
                    {
                        float dx = p.x - x, dz = p.z - z;
                        float d = Mathf.Sqrt(dx * dx + dz * dz);
                        if (d < p.y) uncovered *= SmoothStep(0.45f, 1f, d / p.y);
                        if (uncovered <= 0.01f) return 1f;
                    }
                }
                return 1f - uncovered;
            }

            private static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
        }
    }
}
