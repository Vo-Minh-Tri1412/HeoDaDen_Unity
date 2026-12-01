using System.Collections.Generic;
using System.IO;
using MochiGrove.World.Runtime.Ecosystem;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.World.Editor.Ecosystem
{
    /// <summary>
    /// Creates the first authoring assets (profile + slice) once. After creation the assets are the source of truth and
    /// are edited in the Inspector; rebuilding never overwrites them unless a reset is requested explicitly.
    /// </summary>
    public static class EcosystemDefaults
    {
        public const string Folder = "Assets/MochiGrove/World/Authoring/v005/Ecosystem";
        public const string ProfilePath = Folder + "/EasternForestEdge.asset";
        public const string SlicePath = Folder + "/ForestEdgeSlice.asset";
        private const string Models = "Assets/ThirdParty/RealisticEnvironment/";

        public static EcosystemSlice EnsureSlice(bool reset)
        {
            WorldAssetFiles.EnsureFolder(Folder);
            var profile = AssetDatabase.LoadAssetAtPath<EcosystemProfile>(ProfilePath);
            if (!profile || reset)
            {
                if (!profile)
                {
                    profile = ScriptableObject.CreateInstance<EcosystemProfile>();
                    AssetDatabase.CreateAsset(profile, ProfilePath);
                }
                ConfigureEasternForestEdge(profile);
                EditorUtility.SetDirty(profile);
            }
            var slice = AssetDatabase.LoadAssetAtPath<EcosystemSlice>(SlicePath);
            if (!slice || reset)
            {
                if (!slice)
                {
                    slice = ScriptableObject.CreateInstance<EcosystemSlice>();
                    AssetDatabase.CreateAsset(slice, SlicePath);
                }
                slice.profile = profile;
                slice.marginMetres = 160;
                slice.detailCellMetres = 0.55f;
                slice.trail = new List<Vector2>
                {
                    new Vector2(-150, -28), new Vector2(-105, -6), new Vector2(-62, -14), new Vector2(-24, 6),
                    new Vector2(12, 24), new Vector2(52, 16), new Vector2(92, 34), new Vector2(150, 48)
                };
                EditorUtility.SetDirty(slice);
            }
            AssetDatabase.SaveAssets();
            return slice;
        }

        /// <summary>
        /// Temperate broadleaf forest (oak/elm/birch) meeting the central meadow, layered the way such a forest is
        /// structured: canopy, pioneer regeneration in light gaps, shade-tolerant saplings, a shrub mantle at the edge,
        /// root flares at trunks, coarse woody debris with bark and branches around it, rock outcrops on slopes with
        /// scree halos, a moisture-driven herb layer (ferns, wood sorrel, moss) and disturbance plants along trails.
        /// </summary>
        private static void ConfigureEasternForestEdge(EcosystemProfile profile)
        {
            var stands = new EcosystemStandSettings
            {
                patchScaleMetres = 150, octaves = 3, biomeInfluence = 1.1f, forestBias = -0.06f,
                edgeSoftness = 0.08f, trailClearingMetres = 6, trailClearingFeatherMetres = 9
            };
            var layers = new List<EcosystemLayer>
            {
                // ---- Woody structure
                new EcosystemLayer
                {
                    id = "canopy", densityPer100m2 = 2.4f, minSpacing = 5f, footprintRadius = 0.9f, crownRadius = 6f,
                    includeMargin = true, forestInterior = 1, forestEdge = 0.45f, openGround = 0.015f, moistureAffinity = 0.15f,
                    clusterScaleMetres = 30, clusterStrength = 0.35f, scaleRange = new Vector2(0.8f, 1.2f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 3.5f,
                    species = List(Species("oak-tree-6468dd4d3eb240ef902b9057d9913606", 3, height: 19),
                        Species("elm-tree-f36443d3e59946bfa38b3f5cb90ea5fa", 2, height: 21),
                        Species("birch-tree-aa842dffd9654d33b8b91170ce83c172", 2, height: 17))
                },
                new EcosystemLayer
                {
                    id = "edge-trees", densityPer100m2 = 1.2f, minSpacing = 3.2f, footprintRadius = 0.5f, crownRadius = 2.2f,
                    includeMargin = true, forestInterior = 0.1f, forestEdge = 1, openGround = 0.06f,
                    clusterScaleMetres = 18, clusterStrength = 0.5f, scaleRange = new Vector2(0.8f, 1.25f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 2.5f,
                    species = List(Species("tree_small_02", 2), Species("juniper-e74c7156984542c2a4cdf6ce8a0c8e96", 1, height: 4.5f))
                },
                new EcosystemLayer
                {
                    // Pioneers (young birch) need light: they fill canopy gaps, not closed forest.
                    id = "gap-regeneration", densityPer100m2 = 2.5f, minSpacing = 2.2f, footprintRadius = 0.3f, crownRadius = 1.2f,
                    forestInterior = 1, forestEdge = 0.5f, openGround = 0, shadeAffinity = -0.85f,
                    clusterScaleMetres = 10, clusterStrength = 0.6f, scaleRange = new Vector2(0.55f, 1.1f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 2f,
                    species = List(Species("birch-tree-aa842dffd9654d33b8b91170ce83c172", 2, height: 5.5f),
                        Species("tree_small_02", 1), Species("pine_sapling_small", 0.6f, split: true))
                },
                new EcosystemLayer
                {
                    // Shade-tolerant saplings wait under the canopy.
                    id = "shade-saplings", densityPer100m2 = 1.4f, minSpacing = 2.5f, footprintRadius = 0.25f,
                    forestInterior = 1, forestEdge = 0.3f, openGround = 0, shadeAffinity = 0.4f, moistureAffinity = 0.2f,
                    clusterScaleMetres = 14, clusterStrength = 0.5f, scaleRange = new Vector2(0.7f, 1.4f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 1.8f,
                    species = List(Species("fir_sapling", 2, split: true), Species("fir_sapling_medium", 1, split: true))
                },
                new EcosystemLayer
                {
                    id = "shrubs", densityPer100m2 = 3f, minSpacing = 1.6f, footprintRadius = 0.4f,
                    forestInterior = 0.35f, forestEdge = 1, openGround = 0.08f, shadeAffinity = -0.3f,
                    clusterScaleMetres = 12, clusterStrength = 0.6f, scaleRange = new Vector2(0.8f, 1.35f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 1.8f,
                    species = List(Species("shrub_01", 1, split: true), Species("shrub_02", 1, split: true),
                        Species("shrub_03", 1, split: true), Species("shrub_04", 1))
                },
                new EcosystemLayer
                {
                    // Root flares radiate from big trunks.
                    id = "roots", densityPer100m2 = 10f, minSpacing = 1.1f, ignoreFootprints = true,
                    nearLayer = "canopy", nearDistance = new Vector2(0.6f, 2.4f), nearStrength = 1f, faceAwayFromNear = true,
                    scaleRange = new Vector2(0.9f, 1.4f), alignToSlope = 0.7f, sinkFraction = new Vector2(0.1f, 0.3f),
                    slopeDegrees = new Vector2(0, 40), trailClearanceMetres = 1.2f,
                    species = List(Species("root_cluster_02", 2, split: true), Species("single_root", 1),
                        Species("root_cluster_01", 0.5f))
                },
                // ---- Coarse woody debris
                new EcosystemLayer
                {
                    id = "deadwood", densityPer100m2 = 0.45f, minSpacing = 4.5f, footprintRadius = 0.6f,
                    forestInterior = 1, forestEdge = 0.35f, openGround = 0.02f, moistureAffinity = 0.3f,
                    nearLayer = "canopy", nearDistance = new Vector2(1.5f, 10f), nearStrength = 0.4f,
                    scaleRange = new Vector2(0.85f, 1.2f), alignToSlope = 0.85f, sinkFraction = new Vector2(0.05f, 0.15f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 2f,
                    species = List(Species("dead_tree_trunk_02", 1), Species("dead_tree_trunk", 1),
                        Species("tree_stump_01", 1), Species("tree_stump_02", 1))
                },
                new EcosystemLayer
                {
                    id = "debris", densityPer100m2 = 6f, minSpacing = 0.9f, ignoreFootprints = true,
                    forestInterior = 1, forestEdge = 0.5f, openGround = 0,
                    nearLayer = "deadwood", nearDistance = new Vector2(0.3f, 4f), nearStrength = 0.75f,
                    scaleRange = new Vector2(0.8f, 1.3f), alignToSlope = 1f, sinkFraction = new Vector2(0f, 0.1f),
                    slopeDegrees = new Vector2(0, 40), trailClearanceMetres = 1.2f,
                    species = List(Species("bark_debris_01", 2, split: true), Species("dry_branches_medium_01", 2, split: true))
                },
                // ---- Rock
                new EcosystemLayer
                {
                    // Bedrock breaks through only on steeper, drier ground.
                    id = "outcrops", densityPer100m2 = 0.4f, minSpacing = 7f, footprintRadius = 2f,
                    forestInterior = 0.8f, forestEdge = 0.8f, openGround = 0.6f, moistureAffinity = -0.5f,
                    clusterScaleMetres = 50, clusterStrength = 0.8f, scaleRange = new Vector2(0.7f, 1.4f),
                    alignToSlope = 0.5f, sinkFraction = new Vector2(0.2f, 0.4f),
                    slopeDegrees = new Vector2(12, 55), trailClearanceMetres = 3f,
                    species = List(Species("rock_face_01", 1), Species("namaqualand_boulder_04", 1))
                },
                new EcosystemLayer
                {
                    id = "boulders", densityPer100m2 = 0.35f, minSpacing = 4.5f, footprintRadius = 1.1f,
                    forestInterior = 0.8f, forestEdge = 0.8f, openGround = 0.35f, moistureAffinity = -0.2f,
                    clusterScaleMetres = 35, clusterStrength = 0.85f, scaleRange = new Vector2(0.6f, 1.5f),
                    alignToSlope = 0.6f, sinkFraction = new Vector2(0.15f, 0.35f),
                    slopeDegrees = new Vector2(0, 45), trailClearanceMetres = 2.5f,
                    species = List(Species("boulder_01", 1), Species("namaqualand_boulder_02", 1),
                        Species("namaqualand_boulder_03", 1), Species("namaqualand_boulder_05", 1),
                        Species("rock_moss_set_01", 2, split: true), Species("rock_07", 1))
                },
                new EcosystemLayer
                {
                    // Scree: broken stone collects around boulders.
                    id = "stones", densityPer100m2 = 3f, minSpacing = 1.1f, footprintRadius = 0.15f,
                    forestInterior = 0.6f, forestEdge = 0.6f, openGround = 0.4f,
                    nearLayer = "boulders", nearDistance = new Vector2(0.8f, 6f), nearStrength = 0.7f,
                    clusterScaleMetres = 25, clusterStrength = 0.5f, scaleRange = new Vector2(0.8f, 1.4f),
                    alignToSlope = 0.9f, sinkFraction = new Vector2(0.1f, 0.25f),
                    slopeDegrees = new Vector2(0, 45), trailClearanceMetres = 1.2f,
                    species = List(Species("namaqualand_stones_01", 2, split: true), Species("stone_01", 1),
                        Species("rock_moss_set_02", 1.5f, split: true), Species("namaqualand_boulders_01", 1, split: true),
                        Species("rock_09", 1))
                },
                // ---- Herb layer
                new EcosystemLayer
                {
                    id = "ferns", densityPer100m2 = 30f, minSpacing = 0.7f,
                    forestInterior = 1, forestEdge = 0.6f, openGround = 0, shadeAffinity = 0.35f, moistureAffinity = 0.75f,
                    clusterScaleMetres = 9, clusterStrength = 0.55f, scaleRange = new Vector2(0.8f, 1.35f),
                    slopeDegrees = new Vector2(0, 36), trailClearanceMetres = 1.4f,
                    species = List(Species("fern_02", 1, split: true))
                },
                new EcosystemLayer
                {
                    // Wood sorrel, periwinkle and lesser celandine carpet moist, shaded floor.
                    id = "forest-herbs", renderMode = EcosystemRenderMode.TerrainDetail, densityPer100m2 = 300f, minSpacing = 0.4f,
                    forestInterior = 1, forestEdge = 0.5f, openGround = 0, shadeAffinity = 0.6f, moistureAffinity = 0.45f,
                    clusterScaleMetres = 6, clusterStrength = 0.65f, scaleRange = new Vector2(1.4f, 2.4f), alignToSlope = 0.6f,
                    slopeDegrees = new Vector2(0, 36), trailClearanceMetres = 1.1f,
                    species = List(Species("shrub_sorrel_01", 3, split: true), Species("periwinkle_plant", 1, split: true),
                        Species("celandine_01", 0.6f, split: true))
                },
                new EcosystemLayer
                {
                    id = "moss", renderMode = EcosystemRenderMode.TerrainDetail, densityPer100m2 = 500f, minSpacing = 0.3f,
                    ignoreFootprints = true, forestInterior = 1, forestEdge = 0.5f, openGround = 0.05f, moistureAffinity = 0.6f,
                    nearLayer = "boulders", nearDistance = new Vector2(0f, 3.5f), nearStrength = 0.5f,
                    clusterScaleMetres = 5, clusterStrength = 0.6f, scaleRange = new Vector2(1.0f, 2.2f), alignToSlope = 1f,
                    slopeDegrees = new Vector2(0, 45), trailClearanceMetres = 0.9f,
                    species = List(Species("moss_01", 1, split: true))
                },
                new EcosystemLayer
                {
                    // Nitrophilous disturbance plants follow trails and edges.
                    id = "nettles", renderMode = EcosystemRenderMode.TerrainDetail, densityPer100m2 = 90f, minSpacing = 0.5f,
                    forestInterior = 0.15f, forestEdge = 0.9f, openGround = 0.25f, moistureAffinity = 0.2f, trailEdgeAffinity = 1f,
                    clusterScaleMetres = 6, clusterStrength = 0.7f, scaleRange = new Vector2(0.9f, 1.4f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 1.3f,
                    species = List(Species("nettle_plant", 2, split: true), Species("weed_plant_02", 1, split: true))
                },
                new EcosystemLayer
                {
                    id = "forest-grass", renderMode = EcosystemRenderMode.TerrainDetail, densityPer100m2 = 160f, minSpacing = 0.4f,
                    forestInterior = 0.45f, forestEdge = 0.6f, openGround = 0, shadeAffinity = -0.3f,
                    clusterScaleMetres = 7, clusterStrength = 0.6f, scaleRange = new Vector2(0.7f, 1.1f), alignToSlope = 0.5f,
                    slopeDegrees = new Vector2(0, 35), trailClearanceMetres = 1.2f,
                    species = List(Species("grass_bermuda_01", 1, split: true))
                },
                // ---- Meadow
                new EcosystemLayer
                {
                    id = "grass", renderMode = EcosystemRenderMode.TerrainDetail, densityPer100m2 = 1800f, minSpacing = 0.32f,
                    forestInterior = 0.15f, forestEdge = 0.85f, openGround = 1, shadeAffinity = -0.45f,
                    clusterScaleMetres = 8, clusterStrength = 0.3f, scaleRange = new Vector2(1.0f, 1.6f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 1.0f,
                    species = List(Species("grass_medium_01", 3, split: true), Species("grass_medium_02", 2, split: true),
                        Species("grass_bermuda_01", 1, split: true))
                },
                new EcosystemLayer
                {
                    id = "flowers", densityPer100m2 = 3f, minSpacing = 0.7f,
                    forestInterior = 0, forestEdge = 0.4f, openGround = 1,
                    clusterScaleMetres = 14, clusterStrength = 0.8f, scaleRange = new Vector2(0.85f, 1.2f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 1.2f,
                    species = List(Species("dandelion_01", 1, split: true),
                        Species("daisies-c914e2eb8bab46e0b60b891aa4b125fe", 1, height: 0.35f))
                },
            };
            profile.Configure("Forest", "Meadow", stands, layers);
        }

        /// <summary>Broadleaf leaf litter, moss and trail-soil terrain layers (created once, then editable).</summary>
        public static (TerrainLayer litter, TerrainLayer moss, TerrainLayer path) EnsureGroundLayers()
        {
            string folder = Folder + "/Layers";
            WorldAssetFiles.EnsureFolder(folder);
            // Summer broadleaf litter is brown, not autumn orange: the scanned leaves are toned down via the remap.
            return (Ground(folder, "Litter", "forest_leaves_02/forest_leaves_02_diffuse_2k.jpg", "forest_leaves_02/forest_leaves_02_nor_gl_2k.png", 3.2f,
                    new Vector4(0.62f, 0.6f, 0.5f, 1f)),
                Ground(folder, "Moss", "Moss001/Moss001_2K-JPG_Color.jpg", "Moss001/Moss001_2K-JPG_NormalGL.jpg", 2.6f, Vector4.one),
                Ground(folder, "TrailSoil", "forest_floor/forest_floor_diff_2k.jpg", "forest_floor/forest_floor_nor_gl_2k.png", 2.4f,
                    new Vector4(0.9f, 0.85f, 0.78f, 1f)));
        }

        private static TerrainLayer Ground(string folder, string name, string albedo, string normal, float tile, Vector4 tint)
        {
            string path = folder + "/" + name + ".terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer)
            {
                layer.diffuseRemapMax = tint;
                EditorUtility.SetDirty(layer);
                return layer;
            }
            string normalPath = Models + normal;
            var importer = (TextureImporter)AssetImporter.GetAtPath(normalPath)
                           ?? throw new FileNotFoundException("Normal map not imported: " + normalPath);
            if (importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            layer = new TerrainLayer
            {
                diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Models + albedo)
                                 ?? throw new FileNotFoundException("Texture not imported: " + albedo),
                normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath),
                tileSize = new Vector2(tile, tile), normalScale = 1f, smoothness = 0.05f, diffuseRemapMax = tint
            };
            AssetDatabase.CreateAsset(layer, path);
            return layer;
        }

        private static List<EcosystemSpecies> List(params EcosystemSpecies[] species) => new List<EcosystemSpecies>(species);

        private static EcosystemSpecies Species(string folder, float weight, float height = 0, bool split = false)
        {
            string directory = Models + folder;
            string file = null;
            foreach (string candidate in Directory.GetFiles(directory))
                if (candidate.EndsWith(".gltf") || candidate.EndsWith(".glb")) { file = candidate.Replace('\\', '/'); break; }
            var model = file == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(file);
            if (!model) throw new FileNotFoundException("Ecosystem model is missing or not imported: " + directory);
            return new EcosystemSpecies { model = model, weight = weight, targetHeightMetres = height, splitVariants = split };
        }
    }
}
