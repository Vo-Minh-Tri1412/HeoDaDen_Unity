using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using MochiGrove.World.Runtime.Ecosystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace MochiGrove.World.Editor.Ecosystem
{
    /// <summary>
    /// Builds a reviewable scene for one <see cref="EcosystemSlice"/>: terrain from the v005 source heightfield, ground
    /// painting driven by the same stand field as the scatter, all placements, review lighting and captures.
    /// </summary>
    public static class EcosystemSliceBuilder
    {
        private const string Authoring = "Assets/MochiGrove/World/Authoring/v005";
        private const string GeneratedRoot = "Assets/MochiGrove/World/Generated/Ecosystem/Slices";

        [MenuItem("MochiGrove/World Island/Ecosystem/Build forest edge slice")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var slice = EcosystemDefaults.EnsureSlice(false);
            Build(slice, null);
        }

        [MenuItem("MochiGrove/World Island/Ecosystem/Build forest edge slice + captures")]
        public static void BuildWithCapturesFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var slice = EcosystemDefaults.EnsureSlice(false);
            Build(slice, DefaultCaptureFolder());
        }

        /// <summary>Batch entry: -executeMethod MochiGrove.World.Editor.Ecosystem.EcosystemSliceBuilder.BuildFromCommandLine</summary>
        public static void BuildFromCommandLine()
        {
            int code = 0;
            try
            {
                bool reset = Environment.GetEnvironmentVariable("MOCHI_ECOSYSTEM_RESET") == "1";
                string output = Environment.GetEnvironmentVariable("MOCHI_ECOSYSTEM_OUT");
                if (string.IsNullOrWhiteSpace(output)) output = DefaultCaptureFolder();
                string kind = Environment.GetEnvironmentVariable("MOCHI_ECOSYSTEM_SLICE");
                var slice = string.IsNullOrWhiteSpace(kind) || kind == "Forest"
                    ? EcosystemDefaults.EnsureSlice(reset)
                    : EcosystemDefaults.EnsureBiomeSlice(kind, reset);
                Build(slice, output);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                code = 1;
            }
            EditorApplication.Exit(code);
        }

        public static void Build(EcosystemSlice slice, string captureFolder)
        {
            var clock = Stopwatch.StartNew();
            if (!slice) throw new ArgumentNullException(nameof(slice));
            // Opening a new scene unloads unreferenced assets, so start the scene before resolving any authoring data.
            string slicePath = AssetDatabase.GetAssetPath(slice);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            slice = AssetDatabase.LoadAssetAtPath<EcosystemSlice>(slicePath);
            if (!slice || !slice.profile) throw new InvalidOperationException("Ecosystem slice needs a profile: " + slicePath);
            var settings = AssetDatabase.LoadAssetAtPath<WorldImportSettings>(Authoring + "/ImportSettings.asset");
            if (!settings || settings.Revision != "v005") throw new InvalidOperationException("v005 import settings are missing.");
            var source = WorldSourcePreparation.Load(settings);

            float extent = slice.coreSizeMetres + 2 * slice.marginMetres;
            var origin2 = slice.centerXZ - Vector2.one * extent * 0.5f;
            var trail = SmoothTrail(slice.trail.Select(p => p + slice.centerXZ).ToList(), 8);
            var sourceField = new SourceField(source, slice.profile.SurfaceForest, slice.profile.SurfaceOpen);

            string folder = GeneratedRoot + "/" + slice.name;
            WorldAssetFiles.EnsureFolder(folder);
            var data = BuildTerrainData(slice, folder, origin2, extent, sourceField, trail, out float baseHeight);
            var origin = new Vector3(origin2.x, baseHeight, origin2.y);
            var field = new TerrainField(data, origin, sourceField, trail);
            var scatter = new EcosystemScatter(slice.profile, field, slice.seed);

            var core = new Rect(slice.centerXZ - Vector2.one * slice.coreSizeMetres * 0.5f, Vector2.one * slice.coreSizeMetres);
            var margin = new Rect(origin2 + Vector2.one * 4, Vector2.one * (extent - 8));
            var placements = scatter.Generate(core, margin);
            if (slice.groundFromSource) PaintGroundFromSource(data, origin, sourceField, field, slice.trailWidthMetres);
            else PaintGround(data, origin, scatter, field, slice.trailWidthMetres);
            var library = new EcosystemVariantLibrary();
            var detailCounts = PaintDetails(data, origin, new[] { (scatter, slice.profile) }, library, slice.detailCellMetres, slice.seed);
            double scatterSeconds = clock.Elapsed.TotalSeconds;

            var terrainObject = Terrain.CreateTerrainGameObject(data);
            terrainObject.name = "Terrain";
            terrainObject.transform.position = origin;
            var terrain = terrainObject.GetComponent<Terrain>();
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 2;
            terrain.basemapDistance = 600;
            terrain.detailObjectDistance = 140;
            terrain.detailObjectDensity = 1f;
            var material = AssetDatabase.LoadAssetAtPath<Material>(Authoring + "/Terrain.mat");
            if (material) terrain.materialTemplate = material;

            BuildBackdrop(slice, folder, sourceField, scatter, baseHeight, material);
            var counts = Instantiate(slice.profile, placements, library);
            foreach (var pair in detailCounts) counts[pair.Key] = pair.Value;
            SetupLighting(folder);
            string scenePath = folder + "/" + slice.name + ".unity";
            // Import and variant building leave gigabytes of source meshes/textures loaded; free them before the
            // save and the captures (the forest slice crashed out of memory on a 16 GB machine).
            library = null;
            // Assets this method still uses are only held by locals, which the unloader does not count as references.
            var keep = new Object[] { slice, slice.profile, EcosystemDefaults.EnsureRelief() };
            var flags = keep.Select(o => o.hideFlags).ToArray();
            foreach (var o in keep) o.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            GC.Collect();
            EditorUtility.UnloadUnusedAssetsImmediate(true);
            for (int i = 0; i < keep.Length; i++) keep[i].hideFlags = flags[i];
            if (!EditorSceneManager.SaveScene(scene, scenePath)) throw new IOException("Could not save " + scenePath);

            var report = new StringBuilder();
            report.AppendLine("{");
            report.AppendLine($"  \"slice\": \"{slice.name}\", \"seed\": {slice.seed}, \"centerXZ\": [{F(slice.centerXZ.x)}, {F(slice.centerXZ.y)}],");
            report.AppendLine($"  \"coreSizeMetres\": {F(slice.coreSizeMetres)}, \"sourceDigest\": \"{source.Digest}\", \"scene\": \"{scenePath}\",");
            report.AppendLine($"  \"scatterSeconds\": {F((float)scatterSeconds)}, \"totalSeconds\": {F((float)clock.Elapsed.TotalSeconds)},");
            report.AppendLine("  \"layers\": {" + string.Join(", ", counts.Select(c => $"\"{c.Key}\": {c.Value}")) + "}");
            report.AppendLine("}");
            Debug.Log("[EcosystemSlice] " + report);

            if (!string.IsNullOrEmpty(captureFolder))
            {
                Directory.CreateDirectory(captureFolder);
                File.WriteAllText(Path.Combine(captureFolder, "report.json"), report.ToString());
                CaptureViews(slice, scatter, field, trail, captureFolder);
                Debug.Log("[EcosystemSlice] Captures written to " + captureFolder);
            }
        }

        private static string DefaultCaptureFolder() => Path.GetFullPath(Path.Combine("..", "Builds", "TheBlue",
            "EcosystemSlice-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)));

        // ---------------------------------------------------------------- terrain

        private static TerrainData BuildTerrainData(EcosystemSlice slice, string folder, Vector2 origin, float extent,
            SourceField source, List<Vector2> trail, out float baseHeight)
        {
            var relief = EcosystemDefaults.EnsureRelief().relief;
            int n = slice.heightmapResolution;
            var raw = new float[n, n];
            float min = float.MaxValue, max = float.MinValue;
            float step = extent / (n - 1);
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = origin.x + i * step, z = origin.y + j * step;
                float trailFade = EcosystemScatter.SmoothStep(slice.trailWidthMetres * 0.5f, slice.trailWidthMetres * 0.5f + 3f, TrailDistance(trail, x, z));
                float micro = (Mathf.PerlinNoise(x / 23f + 11.3f, z / 23f - 4.1f) - 0.5f) * 2f * slice.microReliefMetres
                              + (Mathf.PerlinNoise(x / 6.5f - 7.7f, z / 6.5f + 2.9f) - 0.5f) * 0.6f * slice.microReliefMetres;
                float h = source.ReliefElevation(x, z, relief) + micro * Mathf.Lerp(0.25f, 1f, trailFade) - (1f - trailFade) * 0.06f;
                raw[j, i] = h;
                min = Mathf.Min(min, h);
                max = Mathf.Max(max, h);
            }
            baseHeight = min - 2f;
            float range = max - baseHeight + 2f;
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
                raw[j, i] = (raw[j, i] - baseHeight) / range;

            string path = folder + "/Terrain.asset";
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
            if (!data)
            {
                data = new TerrainData();
                AssetDatabase.CreateAsset(data, path);
            }
            data.heightmapResolution = n;
            data.size = new Vector3(extent, range, extent);
            data.SetHeights(0, 0, raw);
            data.alphamapResolution = slice.alphamapResolution;
            data.baseMapResolution = 1024;
            var ground = EcosystemDefaults.EnsureGroundLayers();
            data.terrainLayers = slice.groundFromSource
                ? SourceSurfaces.Select(LoadLayer).Append(LoadLayer("Tundra")).ToArray()
                : new[] { LoadLayer("Meadow"), ground.litter, ground.moss, ground.path, LoadLayer("Rock") };
            EditorUtility.SetDirty(data);
            return data;
        }

        /// <summary>
        /// Low-resolution, object-free terrain (4 km) under the slice so review views have a horizon instead of the
        /// terrain edge. Painted from the same stand field so distant forest/meadow areas match the slice rules.
        /// </summary>
        private static void BuildBackdrop(EcosystemSlice slice, string folder, SourceField source, EcosystemScatter scatter,
            float sliceBase, Material material)
        {
            const float size = 4000f;
            const int n = 257;
            var origin = slice.centerXZ - Vector2.one * size * 0.5f;
            var raw = new float[n, n];
            float min = float.MaxValue, max = float.MinValue;
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float bx = origin.x + i * size / (n - 1), bz = origin.y + j * size / (n - 1);
                float h = source.ReliefElevation(bx, bz, EcosystemDefaults.EnsureRelief().relief) - 0.8f;
                raw[j, i] = h;
                min = Mathf.Min(min, h);
                max = Mathf.Max(max, h);
            }
            float baseHeight = Mathf.Min(min, sliceBase) - 2f, range = max - baseHeight + 2f;
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
                raw[j, i] = (raw[j, i] - baseHeight) / range;

            string path = folder + "/Backdrop.asset";
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
            if (!data)
            {
                data = new TerrainData();
                AssetDatabase.CreateAsset(data, path);
            }
            data.heightmapResolution = n;
            data.size = new Vector3(size, range, size);
            data.SetHeights(0, 0, raw);
            data.alphamapResolution = 256;
            float[,,] maps;
            if (slice.groundFromSource)
            {
                data.terrainLayers = SourceSurfaces.Select(LoadLayer).ToArray();
                maps = new float[256, 256, SourceSurfaces.Length];
                for (int j = 0; j < 256; j++)
                for (int i = 0; i < 256; i++)
                {
                    float x = origin.x + (i + 0.5f) * size / 256f, z = origin.y + (j + 0.5f) * size / 256f, total = 0;
                    for (int k = 0; k < SourceSurfaces.Length; k++) total += maps[j, i, k] = source.Surface(SourceSurfaces[k], x, z);
                    for (int k = 0; k < SourceSurfaces.Length; k++) maps[j, i, k] = total > 0 ? maps[j, i, k] / total : (k == 4 ? 1 : 0);
                }
            }
            else
            {
                data.terrainLayers = new[] { LoadLayer("Meadow"), EcosystemDefaults.EnsureGroundLayers().litter };
                maps = new float[256, 256, 2];
                for (int j = 0; j < 256; j++)
                for (int i = 0; i < 256; i++)
                {
                    float forest = EcosystemScatter.SmoothStep(0.3f, 0.7f,
                        scatter.Forestness(origin.x + (i + 0.5f) * size / 256f, origin.y + (j + 0.5f) * size / 256f));
                    maps[j, i, 0] = 1f - forest;
                    maps[j, i, 1] = forest;
                }
            }
            data.SetAlphamaps(0, 0, maps);
            EditorUtility.SetDirty(data);
            var backdrop = Terrain.CreateTerrainGameObject(data);
            backdrop.name = "Backdrop terrain (no objects)";
            backdrop.transform.position = new Vector3(origin.x, baseHeight, origin.y);
            var terrain = backdrop.GetComponent<Terrain>();
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 8;
            if (material) terrain.materialTemplate = material;
        }

        private static TerrainLayer LoadLayer(string id) =>
            AssetDatabase.LoadAssetAtPath<TerrainLayer>(Authoring + "/Surfaces/" + id + ".terrainlayer")
            ?? throw new FileNotFoundException("Missing v005 terrain layer " + id);

        /// <summary>v005 source surfaces in the order used by the cell terrains' palette.</summary>
        private static readonly string[] SourceSurfaces = { "Snow", "Rock", "Arid", "Forest", "Meadow", "Sand", "Tundra" };

        /// <summary>Ground painted the way the real island cells are: from the source surface masks, plus the trail.</summary>
        private static void PaintGroundFromSource(TerrainData data, Vector3 origin, SourceField source, TerrainField field, float trailWidth)
        {
            int n = data.alphamapResolution, layers = SourceSurfaces.Length + 1;
            var maps = new float[n, n, layers];
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = origin.x + (i + 0.5f) / n * data.size.x, z = origin.z + (j + 0.5f) / n * data.size.z;
                float breakup = Mathf.PerlinNoise(x / 3.1f + 5.3f, z / 3.1f - 1.7f) - 0.5f;
                float trail = 1f - EcosystemScatter.SmoothStep(trailWidth * 0.45f, trailWidth * 0.45f + 1.3f, field.TrailDistance(x, z) + breakup * 0.9f);
                float total = 0;
                for (int k = 0; k < SourceSurfaces.Length; k++)
                    total += maps[j, i, k] = Mathf.Max(0f, source.Surface(SourceSurfaces[k], x, z) * (1f + breakup * 0.6f));
                // Steep ground is bare rock whatever the biome: cliff bands and gully walls read as stone.
                float slope = Vector3.Angle(Vector3.up, field.Normal(x, z));
                float rock = EcosystemScatter.SmoothStep(32f, 44f, slope + breakup * 8f);
                for (int k = 0; k < SourceSurfaces.Length; k++) maps[j, i, k] *= 1f - rock;
                maps[j, i, 1] += total * rock;
                for (int k = 0; k < SourceSurfaces.Length; k++)
                    maps[j, i, k] = (total > 0 ? maps[j, i, k] / total : (k == 4 ? 1f : 0f)) * (1f - trail);
                maps[j, i, SourceSurfaces.Length] = trail;
            }
            data.SetAlphamaps(0, 0, maps);
            EditorUtility.SetDirty(data);
        }

        private static void PaintGround(TerrainData data, Vector3 origin, EcosystemScatter scatter, TerrainField field, float trailWidth)
        {
            // Layers: 0 meadow, 1 broadleaf litter, 2 moss, 3 trail soil, 4 rock.
            int n = data.alphamapResolution;
            var maps = new float[n, n, 5];
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = origin.x + (i + 0.5f) / n * data.size.x, z = origin.z + (j + 0.5f) / n * data.size.z;
                float breakup = Mathf.PerlinNoise(x / 3.1f + 5.3f, z / 3.1f - 1.7f) - 0.5f;
                float trail = 1f - EcosystemScatter.SmoothStep(trailWidth * 0.45f, trailWidth * 0.45f + 1.3f, field.TrailDistance(x, z) + breakup * 0.9f);
                float slope = Vector3.Angle(Vector3.up, field.Normal(x, z));
                float rock = EcosystemScatter.SmoothStep(30f, 40f, slope + breakup * 6f);
                float forest = EcosystemScatter.SmoothStep(0.22f, 0.7f, scatter.Forestness(x, z) + breakup * 0.25f);
                // Moss: moist hollows, around boulders and deadwood, a little everywhere under closed canopy.
                float near = Mathf.Max(scatter.Proximity("boulders", x, z, 3.5f), scatter.Proximity("deadwood", x, z, 2.5f));
                float mossShare = Mathf.Clamp01(field.Moisture(x, z) * 0.9f + near * 0.8f - 0.05f + breakup * 0.6f);
                float rest = 1f - trail;
                float rockW = rock * rest;
                float forestW = forest * (rest - rockW);
                maps[j, i, 0] = Mathf.Max(0f, rest - rockW - forestW);
                maps[j, i, 1] = forestW * (1f - mossShare);
                maps[j, i, 2] = forestW * mossShare;
                maps[j, i, 3] = trail;
                maps[j, i, 4] = rockW;
            }
            data.SetAlphamaps(0, 0, maps);
            EditorUtility.SetDirty(data);
        }

        // ---------------------------------------------------------------- placements

        private static Dictionary<string, int> Instantiate(EcosystemProfile profile, List<EcosystemPlacement> placements,
            EcosystemVariantLibrary library)
        {
            var layers = profile.Layers;
            var parents = new Transform[layers.Count];
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            var root = new GameObject("Ecosystem").transform;
            for (int i = 0; i < layers.Count; i++)
            {
                if (layers[i].renderMode != EcosystemRenderMode.Instances) continue;
                parents[i] = new GameObject(layers[i].Id).transform;
                parents[i].SetParent(root, false);
                counts[layers[i].Id] = 0;
            }
            foreach (var placement in placements)
            {
                var layer = layers[placement.Layer];
                var species = layer.species[placement.Species];
                var variants = library.Get(species, profile.SnowCover);
                var variant = variants[(int)(placement.VariantSeed % (uint)variants.Length)];
                float normalise = species.targetHeightMetres > 0 ? species.targetHeightMetres / variant.Height : 1f;
                float scale = normalise * placement.Scale;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(variant.Prefab, parents[placement.Layer]);
                instance.transform.localScale = new Vector3(scale * placement.Width, scale, scale * placement.Width);
                var up = placement.Rotation * Vector3.up;
                instance.transform.SetPositionAndRotation(placement.Position - up * (placement.Sink * variant.Height * scale), placement.Rotation);
                counts[layer.Id]++;
            }
            return counts;
        }

        /// <summary>
        /// Paints TerrainDetail layers into instance-count detail maps (GPU-instanced meshes). Returns the total
        /// instance count per layer.
        /// </summary>
        /// <summary>
        /// Paints the TerrainDetail layers of one or more ecosystems into instance-count detail maps (GPU-instanced
        /// meshes). Prototypes are shared across ecosystems, so a species used by two biomes is one prototype whose
        /// counts add up across the transition. Returns the total instance count per profile/layer.
        /// </summary>
        internal static Dictionary<string, int> PaintDetails(TerrainData data, Vector3 origin,
            IReadOnlyList<(EcosystemScatter scatter, EcosystemProfile profile)> sources,
            EcosystemVariantLibrary library, float cellMetres, int seed)
        {
            const int maxVariantsPerSpecies = 6;
            var prototypes = new List<DetailPrototype>();
            var prototypeIndex = new Dictionary<GameObject, int>();
            var layerPrototypes = new List<(EcosystemScatter scatter, string key, int layer, List<(int prototype, float share)> entries)>();
            foreach (var (scatter, profile) in sources)
            for (int layerIndex = 0; layerIndex < profile.Layers.Count; layerIndex++)
            {
                var layer = profile.Layers[layerIndex];
                if (layer.renderMode != EcosystemRenderMode.TerrainDetail) continue;
                var entries = new List<(int, float)>();
                float total = layer.species.Sum(s => s.weight);
                foreach (var species in layer.species)
                {
                    var all = library.Get(species, profile.SnowCover);
                    // Tiny, dead and flattened variants read as noise at eye level; keep them only if nothing else exists.
                    var preferred = all.Where(v => !IsWeakGroundCover(v.Prefab.name)).ToArray();
                    var chosen = (preferred.Length > 0 ? preferred : all).Take(maxVariantsPerSpecies).ToArray();
                    var prefabs = chosen.Select(library.DetailPrefab).Where(p => p).ToList();
                    // Detail meshes are in source size; the prototype scale brings them to the species height.
                    float tallest = chosen.Length > 0 ? chosen.Max(v => v.Height) : 1f;
                    float normalise = species.targetHeightMetres > 0 && tallest > 0.001f ? species.targetHeightMetres / tallest : 1f;
                    if (prefabs.Count == 0) throw new InvalidDataException("No single-mesh detail variant for " + species.model.name);
                    foreach (var prefab in prefabs)
                    {
                        if (!prototypeIndex.TryGetValue(prefab, out int index))
                        {
                            var prototype = new DetailPrototype
                            {
                                usePrototypeMesh = true, prototype = prefab, useInstancing = true,
                                renderMode = DetailRenderMode.VertexLit,
                                minWidth = layer.scaleRange.x * normalise, maxWidth = layer.scaleRange.y * normalise,
                                minHeight = layer.scaleRange.x * normalise, maxHeight = layer.scaleRange.y * normalise,
                                noiseSpread = 0.35f, healthyColor = Color.white, dryColor = new Color(0.86f, 0.84f, 0.7f),
                                alignToGround = layer.alignToSlope, positionJitter = 1f
                            };
                            if (!prototype.Validate(out string message))
                                throw new InvalidDataException("Invalid detail prototype " + prefab.name + ": " + message);
                            index = prototypes.Count;
                            prototypes.Add(prototype);
                            prototypeIndex.Add(prefab, index);
                        }
                        entries.Add((index, species.weight / total / prefabs.Count));
                    }
                }
                string key = sources.Count > 1 ? profile.name + "/" + layer.Id : layer.Id;
                layerPrototypes.Add((scatter, key, layerIndex, entries));
            }
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            if (prototypes.Count == 0) return counts;

            int resolution = Mathf.Clamp(Mathf.CeilToInt(data.size.x / cellMetres / 32f) * 32, 32, 4032);
            data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            data.SetDetailResolution(resolution, 32);
            data.detailPrototypes = prototypes.ToArray();
            float cell = data.size.x / resolution, area = cell * cell;
            var maps = prototypes.Select(_ => new int[resolution, resolution]).ToArray();
            var random = new System.Random(seed);
            foreach (var entry in layerPrototypes) counts[entry.key] = 0;
            for (int j = 0; j < resolution; j++)
            for (int i = 0; i < resolution; i++)
            {
                float x = origin.x + (i + 0.5f) * cell, z = origin.z + (j + 0.5f) * cell;
                foreach (var entry in layerPrototypes)
                {
                    float expected = entry.scatter.DetailDensity(entry.layer, x, z) * area;
                    if (expected <= 0) continue;
                    foreach (var (prototype, share) in entry.entries)
                    {
                        float e = expected * share;
                        int n = (int)e + (random.NextDouble() < e - (int)e ? 1 : 0);
                        if (n <= 0) continue;
                        maps[prototype][j, i] = Mathf.Min(255, maps[prototype][j, i] + n);
                        counts[entry.key] += n;
                    }
                }
            }
            for (int k = 0; k < maps.Length; k++) data.SetDetailLayer(0, 0, k, maps[k]);
            EditorUtility.SetDirty(data);
            return counts;
        }


        private static bool IsWeakGroundCover(string name)
        {
            name = name.ToLowerInvariant();
            return name.Contains("small") || name.Contains("dead") || name.Contains("flattened");
        }

        // ---------------------------------------------------------------- lighting and capture

        private static void SetupLighting(string folder)
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.8f);
            sun.intensity = 2.0f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.92f;
            sun.transform.rotation = Quaternion.Euler(42f, -128f, 0f);
            RenderSettings.sun = sun;

            string skyPath = folder + "/ReviewSky.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (!sky)
            {
                sky = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(sky, skyPath);
            }
            sky.SetFloat("_SunSize", 0.035f);
            sky.SetFloat("_AtmosphereThickness", 1.0f);
            sky.SetColor("_SkyTint", new Color(0.5f, 0.52f, 0.56f));
            sky.SetColor("_GroundColor", new Color(0.5f, 0.56f, 0.6f));
            sky.SetFloat("_Exposure", 1.15f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.15f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.0009f;
            RenderSettings.fogColor = new Color(0.74f, 0.83f, 0.91f);
            DynamicGI.UpdateEnvironment();

            string profilePath = folder + "/ReviewVolume.asset";
            var volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (!volumeProfile)
            {
                volumeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(volumeProfile, profilePath);
            }
            T Component<T>() where T : VolumeComponent
            {
                if (volumeProfile.TryGet(out T existing)) return existing;
                var added = volumeProfile.Add<T>(true);
                AssetDatabase.AddObjectToAsset(added, volumeProfile);
                return added;
            }
            Component<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var color = Component<ColorAdjustments>();
            // Vivid, sunlit grade: brighter exposure, richer greens, warm highlights with slightly lifted cool shadows.
            color.postExposure.Override(0.3f);
            color.saturation.Override(24f);
            color.contrast.Override(16f);
            var balance = Component<WhiteBalance>();
            balance.temperature.Override(7f);
            balance.tint.Override(3f);
            var tones = Component<ShadowsMidtonesHighlights>();
            tones.shadows.Override(new Vector4(0.96f, 1.0f, 1.04f, 0.04f));
            tones.highlights.Override(new Vector4(1.04f, 1.01f, 0.96f, 0f));
            var bloom = Component<Bloom>();
            bloom.intensity.Override(0.22f);
            bloom.threshold.Override(1.15f);
            bloom.scatter.Override(0.65f);
            EditorUtility.SetDirty(volumeProfile);
            var volume = new GameObject("Review post-processing").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = volumeProfile;
        }

        private static void CaptureViews(EcosystemSlice slice, EcosystemScatter scatter, TerrainField field, List<Vector2> trail, string folder)
        {
            // QualitySettings is a project asset: restore it, or batchmode saves the capture value into ProjectSettings.
            int textureMipmapLimit = QualitySettings.globalTextureMipmapLimit;
            if (Application.isBatchMode && Environment.GetEnvironmentVariable("MOCHI_ECOSYSTEM_FULL_TEXTURES") != "1")
            {
                // Quarter-resolution textures and a shorter grass/shadow range: the forest capture crashed the
                // 16 GB / 4 GB VRAM machine. Review shots only; the saved scene keeps its own settings.
                QualitySettings.globalTextureMipmapLimit = 2;
                foreach (var t in Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None)) t.detailObjectDistance = 90;
            }
            var camera = new GameObject("Review camera").AddComponent<Camera>();
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 4000f;
            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.renderShadows = true;

            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            float shadowDistance = pipeline ? pipeline.shadowDistance : 0;
            try
            {
                if (pipeline) pipeline.shadowDistance = Application.isBatchMode ? 150f : 220f;
                Vector3 Ground(Vector2 p, float lift) => new Vector3(p.x, field.Height(p.x, p.y) + lift, p.y);

                // 1. On the trail in the open, looking along it toward the forest.
                var a = PointOnTrail(trail, 0.22f);
                var b = PointOnTrail(trail, 0.42f);
                Shot(camera, Ground(a, 1.7f), Ground(b, 1.9f), 62, Path.Combine(folder, "01-trail-eye-level.png"));

                // 2. Inside the forest at eye level.
                var inside = FindPoint(slice, scatter, field, f => f, 3.5f);
                var lookInside = BestDirection(scatter, inside, 18f, true);
                Shot(camera, Ground(inside, 1.7f), Ground(inside + lookInside * 25f, 2.4f), 62, Path.Combine(folder, "02-forest-eye-level.png"));

                // 3. Forest edge seen from the meadow, low drone height.
                var edge = FindPoint(slice, scatter, field, f => 1f - Mathf.Abs(f - 0.5f) * 2f, 0f);
                var toForest = Gradient(scatter, edge);
                var eye = edge - toForest * 85f;
                Shot(camera, Ground(eye, 30f), Ground(edge + toForest * 20f, 5f), 55, Path.Combine(folder, "03-forest-edge.png"));

                // 4. Overview of the whole slice.
                var centre = slice.centerXZ;
                var overview = centre + new Vector2(-0.62f, -0.75f) * slice.coreSizeMetres;
                Shot(camera, Ground(overview, 120f), Ground(centre, 0f), 50, Path.Combine(folder, "04-overview.png"));

                // 5. Top-down: distribution pattern.
                camera.orthographic = true;
                camera.orthographicSize = slice.coreSizeMetres * 0.5f;
                var top = Ground(centre, 600f);
                camera.transform.SetPositionAndRotation(top, Quaternion.Euler(90f, 0f, 0f));
                RenderSettings.fog = false;
                Capture(camera, Path.Combine(folder, "05-top-down.png"), 1400, 1400);
                RenderSettings.fog = true;
                camera.orthographic = false;
            }
            finally
            {
                if (pipeline) pipeline.shadowDistance = shadowDistance;
                QualitySettings.globalTextureMipmapLimit = textureMipmapLimit;
                Object.DestroyImmediate(camera.gameObject);
            }
        }

        private static void Shot(Camera camera, Vector3 eye, Vector3 target, float fov, string path)
        {
            camera.fieldOfView = fov;
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            Capture(camera, path, 1920, 1080);
        }

        private static void Capture(Camera camera, string path, int width, int height)
        {
            var active = RenderTexture.active;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var frame = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request))
                    throw new InvalidOperationException("The active GPU cannot render the review camera.");
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                frame.Apply();
                File.WriteAllBytes(path, frame.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(frame);
            }
        }

        private static Vector2 PointOnTrail(List<Vector2> trail, float t)
        {
            float total = 0;
            for (int i = 1; i < trail.Count; i++) total += Vector2.Distance(trail[i - 1], trail[i]);
            float goal = total * Mathf.Clamp01(t);
            for (int i = 1; i < trail.Count; i++)
            {
                float length = Vector2.Distance(trail[i - 1], trail[i]);
                if (goal <= length) return Vector2.Lerp(trail[i - 1], trail[i], goal / length);
                goal -= length;
            }
            return trail[trail.Count - 1];
        }

        private static Vector2 FindPoint(EcosystemSlice slice, EcosystemScatter scatter, TerrainField field, Func<float, float> score, float trailAvoid)
        {
            Vector2 best = slice.centerXZ;
            float bestScore = float.MinValue;
            float half = slice.coreSizeMetres * 0.35f;
            for (float z = -half; z <= half; z += 4f)
            for (float x = -half; x <= half; x += 4f)
            {
                var p = slice.centerXZ + new Vector2(x, z);
                if (field.TrailDistance(p.x, p.y) < trailAvoid) continue;
                float s = score(scatter.Forestness(p.x, p.y)) - (p - slice.centerXZ).magnitude * 0.0015f;
                // Keep review cameras out of logs, boulders and trunks.
                if (scatter.Proximity("deadwood", p.x, p.y, 5f) > 0 || scatter.Proximity("boulders", p.x, p.y, 5f) > 0 ||
                    scatter.Proximity("canopy", p.x, p.y, 2.5f) > 0) s -= 10f;
                if (s > bestScore) { bestScore = s; best = p; }
            }
            return best;
        }

        private static Vector2 BestDirection(EcosystemScatter scatter, Vector2 from, float distance, bool towardForest)
        {
            Vector2 best = Vector2.right;
            float bestScore = float.MinValue;
            for (int i = 0; i < 16; i++)
            {
                float angle = i * Mathf.PI * 2f / 16f;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var p = from + dir * distance;
                float f = scatter.Forestness(p.x, p.y);
                float s = towardForest ? f : -f;
                if (s > bestScore) { bestScore = s; best = dir; }
            }
            return best;
        }

        private static Vector2 Gradient(EcosystemScatter scatter, Vector2 p)
        {
            const float d = 6f;
            var g = new Vector2(scatter.Forestness(p.x + d, p.y) - scatter.Forestness(p.x - d, p.y),
                scatter.Forestness(p.x, p.y + d) - scatter.Forestness(p.x, p.y - d));
            return g.sqrMagnitude < 1e-6f ? Vector2.right : g.normalized;
        }

        /// <summary>Catmull-Rom subdivision so trails curve instead of zig-zagging between control points.</summary>
        private static List<Vector2> SmoothTrail(List<Vector2> points, int subdivisions)
        {
            if (points.Count < 3) return points;
            var result = new List<Vector2>();
            for (int i = 0; i < points.Count - 1; i++)
            {
                var p0 = points[Mathf.Max(i - 1, 0)];
                var p1 = points[i];
                var p2 = points[i + 1];
                var p3 = points[Mathf.Min(i + 2, points.Count - 1)];
                for (int s = 0; s < subdivisions; s++)
                {
                    float t = s / (float)subdivisions, t2 = t * t, t3 = t2 * t;
                    result.Add(0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                                       (3f * p1 - p0 - 3f * p2 + p3) * t3));
                }
            }
            result.Add(points[points.Count - 1]);
            return result;
        }

        private static float TrailDistance(List<Vector2> trail, float x, float z)
        {
            if (trail.Count < 2) return float.PositiveInfinity;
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

        private static string F(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
