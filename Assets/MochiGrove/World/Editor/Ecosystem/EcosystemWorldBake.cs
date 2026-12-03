using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using MochiGrove.World.Runtime;
using MochiGrove.World.Runtime.Ecosystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace MochiGrove.World.Editor.Ecosystem
{
    /// <summary>
    /// Bakes ecosystem profiles straight into the real v005 cell terrains: placed objects become terrain tree
    /// instances (LODGroup prototypes, instanced and culled by the terrain), ground cover becomes terrain details.
    /// Positions come from the same deterministic, world-keyed scatter as the review slice, so neighbouring cells
    /// agree and a rebuild reproduces the same island. The generated receipt is refreshed for every touched file.
    /// </summary>
    public static class EcosystemWorldBake
    {
        private const string SettingsPath = "Assets/MochiGrove/World/Authoring/v005/ImportSettings.asset";

        [MenuItem("MochiGrove/World Island/Ecosystem/Bake ecology into v005 cells")]
        public static void BakeFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Bake(EcosystemDefaults.EnsureWorldPlan(false), null);
        }

        /// <summary>-executeMethod MochiGrove.World.Editor.Ecosystem.EcosystemWorldBake.BakeFromCommandLine</summary>
        public static void BakeFromCommandLine()
        {
            int code = 0;
            try
            {
                bool reset = System.Environment.GetEnvironmentVariable("MOCHI_ECOSYSTEM_RESET") == "1";
                var plan = EcosystemDefaults.EnsureWorldPlan(reset);
                Bake(plan, System.Environment.GetEnvironmentVariable("MOCHI_ECOSYSTEM_OUT"));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                code = 1;
            }
            EditorApplication.Exit(code);
        }

        public static void Bake(EcosystemWorldPlan plan, string reportFolder)
        {
            var clock = Stopwatch.StartNew();
            string planPath = AssetDatabase.GetAssetPath(plan);
            var settings = AssetDatabase.LoadAssetAtPath<WorldImportSettings>(SettingsPath)
                           ?? throw new InvalidOperationException("Missing " + SettingsPath);
            var previousSelection = Selection.activeObject;
            Selection.activeObject = settings;
            try
            {
                GeneratedAssetLedger.RequireUnchanged(settings.ReceiptPath);
                var source = WorldSourcePreparation.Load(settings);
                var definition = WorldIslandImporter.GetDefinition(settings, source);
                var report = new StringBuilder("{\n  \"cells\": {\n");
                var coordinates = plan.cells.Count > 0
                    ? plan.cells
                    : Enumerable.Range(0, definition.CellsPerAxis * definition.CellsPerAxis)
                        .Select(i => new Vector2Int(i % definition.CellsPerAxis, i / definition.CellsPerAxis)).ToList();
                bool first = true;
                foreach (var cell in coordinates)
                {
                    string scenePath = TerrainCellBaker.ScenePath(settings, cell);
                    if (!File.Exists(scenePath)) throw new FileNotFoundException("Cell is not baked: " + scenePath);
                    var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    plan = AssetDatabase.LoadAssetAtPath<EcosystemWorldPlan>(planPath); // scene switches unload assets
                    var worldCell = WorldPilotValidation.GetCell(scene);
                    string layerFolder = settings.GeneratedDirectory + "/Layers/" + TerrainCellBaker.CellName(cell);
                    var counts = BakeCell(plan, worldCell.Terrain, source, layerFolder);
                    worldCell.Configure(cell, worldCell.Terrain, worldCell.Collider, EcosystemGroundPainter.PhysicalSurfaces);
                    TerrainProxyBaker.Bake(settings, worldCell);
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + scenePath);
                    AssetDatabase.SaveAssets();
                    var updated = new[]
                    {
                        scenePath, AssetDatabase.GetAssetPath(worldCell.Terrain.terrainData),
                        TerrainProxyBaker.AssetPath(settings, cell, "_Mesh.asset"),
                        TerrainProxyBaker.AssetPath(settings, cell, "_Albedo.asset"),
                        TerrainProxyBaker.AssetPath(settings, cell, ".mat")
                    }.Concat(worldCell.Terrain.terrainData.terrainLayers.Select(AssetDatabase.GetAssetPath));
                    GeneratedAssetLedger.RefreshFiles(settings.ReceiptPath, settings.GeneratedDirectory, updated);
                    report.Append(first ? "" : ",\n").Append($"    \"{TerrainCellBaker.CellName(cell)}\": {{")
                        .Append(string.Join(", ", counts.Select(c => $"\"{c.Key}\": {c.Value}"))).Append("}");
                    first = false;
                    Debug.Log($"[EcosystemWorld] {TerrainCellBaker.CellName(cell)} baked: {counts.Values.Sum()} instances/details " +
                              $"({clock.Elapsed.TotalMinutes:0.0} min)");
                }
                report.Append($"\n  }},\n  \"seed\": {plan.seed}, \"minutes\": {clock.Elapsed.TotalMinutes.ToString("0.0", CultureInfo.InvariantCulture)}\n}}\n");
                Debug.Log("[EcosystemWorld] " + report);
                if (!string.IsNullOrEmpty(reportFolder))
                {
                    Directory.CreateDirectory(reportFolder);
                    File.WriteAllText(Path.Combine(reportFolder, "world-ecosystem.json"), report.ToString());
                }
            }
            finally
            {
                Selection.activeObject = previousSelection;
            }
        }

        /// <summary>
        /// Rebuilds the cell heights from the source with the island relief applied. Always computed from the source
        /// (never from the current heights), so re-baking is idempotent and neighbouring cells meet exactly.
        /// </summary>
        private static void ApplyRelief(TerrainData data, Vector3 origin, SourceField source, TerrainRelief relief)
        {
            int n = data.heightmapResolution;
            var heights = new float[n, n];
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = origin.x + i * data.size.x / (n - 1), z = origin.z + j * data.size.z / (n - 1);
                heights[j, i] = Mathf.Clamp01((source.ReliefElevation(x, z, relief) - origin.y) / data.size.y);
            }
            data.SetHeights(0, 0, heights);
        }

        internal static Dictionary<string, int> BakeCell(EcosystemWorldPlan plan, Terrain terrain, SourceRasterSet source,
            string layerFolder)
        {
            var data = terrain.terrainData;
            var origin = terrain.transform.position;
            var relief = EcosystemDefaults.EnsureRelief().relief;
            ApplyRelief(data, origin, new SourceField(source, "Forest", "Meadow"), relief);
            var rect = new Rect(origin.x, origin.z, data.size.x, data.size.z);
            const float neighbourhood = 32f;
            var padded = new Rect(rect.xMin - neighbourhood, rect.yMin - neighbourhood,
                rect.width + 2 * neighbourhood, rect.height + 2 * neighbourhood);
            var library = new EcosystemVariantLibrary();
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            var prototypes = new List<TreePrototype>();
            var prototypeIndex = new Dictionary<GameObject, int>();
            var instances = new List<TreeInstance>();
            var detailSources = new List<(EcosystemScatter, EcosystemProfile)>();
            TerrainField field = null;

            foreach (var profile in plan.profiles)
            {
                var sourceField = new SourceField(source, profile.SurfaceForest, profile.SurfaceOpen);
                field ??= new TerrainField(data, origin, sourceField, null, padding: neighbourhood, relief: relief);
                var profileField = new TerrainField(data, origin, sourceField, null, field);
                var scatter = new EcosystemScatter(profile, profileField, plan.seed);
                // Neighbouring placements can still shade or shelter points inside the baked cell.
                var placements = scatter.Generate(padded, padded);
                detailSources.Add((scatter, profile));
                foreach (var placement in placements)
                {
                    if (!rect.Contains(new Vector2(placement.Position.x, placement.Position.z))) continue;
                    var layer = profile.Layers[placement.Layer];
                    var species = layer.species[placement.Species];
                    var variants = library.Get(species, profile.SnowCover, layer);
                    var variant = variants[(int)(placement.VariantSeed % (uint)variants.Length)];
                    var treePrefab = library.TreePrefab(variant);
                    if (!prototypeIndex.TryGetValue(treePrefab, out int index))
                    {
                        index = prototypes.Count;
                        prototypes.Add(new TreePrototype { prefab = treePrefab });
                        prototypeIndex.Add(treePrefab, index);
                    }
                    float scale = (species.targetHeightMetres > 0 ? species.targetHeightMetres / variant.Height : 1f) * placement.Scale;
                    float sink = placement.Sink * variant.Height * scale;
                    var position = placement.Position;
                    instances.Add(new TreeInstance
                    {
                        position = new Vector3((position.x - origin.x) / data.size.x,
                            Mathf.Clamp01((position.y - sink - origin.y) / data.size.y), (position.z - origin.z) / data.size.z),
                        widthScale = scale * placement.Width, heightScale = scale,
                        rotation = placement.Rotation.eulerAngles.y * Mathf.Deg2Rad,
                        color = Color.white, lightmapColor = Color.white, prototypeIndex = index
                    });
                    string key = profile.name + "/" + layer.Id;
                    counts[key] = counts.TryGetValue(key, out int n) ? n + 1 : 1;
                }
            }

            if (field != null)
            {
                EcosystemGroundPainter.Paint(data, origin, field, detailSources.Select(pair => pair.Item1).ToArray(),
                    EcosystemDefaults.EnsureGroundPalette(), layerForTerrain: template =>
                    {
                        string id = "Ecosystem-" + Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(template));
                        return TerrainSurfaceAuthoring.CellLayer(new TerrainSurfaceDefinition(id, template), origin, layerFolder);
                    });
            }

            data.treeInstances = Array.Empty<TreeInstance>();
            data.treePrototypes = prototypes.ToArray();
            data.RefreshPrototypes();
            data.SetTreeInstances(instances.ToArray(), false);
            foreach (var pair in EcosystemSliceBuilder.PaintDetails(data, origin, detailSources, library, plan.detailCellMetres, plan.seed))
                counts["details/" + pair.Key] = pair.Value;

            const string materialFolder = "Assets/MochiGrove/World/Authoring/v005/Ecosystem";
            terrain.materialTemplate = EcosystemReactiveBake.TerrainMaterial(terrain.materialTemplate, materialFolder);
            EcosystemReactiveBake.LabelTerrain(terrain);
            terrain.drawTreesAndFoliage = true;
            terrain.treeDistance = plan.treeDistance;
            terrain.treeBillboardDistance = plan.treeDistance;
            terrain.treeMaximumFullLODCount = 100000;
            terrain.detailObjectDistance = plan.detailDistance;
            terrain.detailObjectDensity = 1f;
            EditorUtility.SetDirty(data);
            EditorUtility.SetDirty(terrain);
            return counts;
        }
    }
}
