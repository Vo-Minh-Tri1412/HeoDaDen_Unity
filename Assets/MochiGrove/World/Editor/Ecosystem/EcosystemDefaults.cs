using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
                patchScaleMetres = 225, octaves = 2, biomeInfluence = 1.35f, forestBias = 0.025f,
                shadedAspectInfluence = 0.12f, hollowInfluence = 0.17f, moistureInfluence = 0.17f,
                edgeSoftness = 0.08f, trailClearingMetres = 6, trailClearingFeatherMetres = 9
            };
            var layers = new List<EcosystemLayer>
            {
                // ---- Landforms first.
                new EcosystemLayer
                {
                    // Mossy crags, rock walls and outcrops breaking through the forest.
                    id = "crags", densityPer100m2 = 0.012f, minSpacing = 28f, footprintRadius = 6f, includeMargin = true,
                    forestInterior = 0.8f, forestEdge = 0.8f, openGround = 0.4f, moistureAffinity = -0.4f,
                    clusterScaleMetres = 140, clusterStrength = 0.8f, scaleRange = new Vector2(0.7f, 1.4f), alignToSlope = 0.2f,
                    sinkFraction = new Vector2(0.05f, 0.15f), slopeDegrees = new Vector2(0, 50), trailClearanceMetres = 8f,
                    species = List(Mega("forest_rock_wall", 2, 7f), Mega("mossy_rock_formation", 2, 3.5f),
                        Mega("nordic_coastal_cliff_massive_1", 1, 22f), Mega("granite_cliff", 1, 12f), Mega("sharp_cliff_2", 1, 9f))
                },
                new EcosystemLayer
                {
                    // Cliff faces: scanned rock walls set into every steep riser and gully wall.
                    id = "cliff-faces", densityPer100m2 = 0.09f, minSpacing = 9f, footprintRadius = 4f, includeMargin = true,
                    forestInterior = 1, forestEdge = 1, openGround = 1, scaleRange = new Vector2(0.7f, 1.5f), alignToSlope = 0.35f,
                    sinkFraction = new Vector2(0.25f, 0.45f), slopeDegrees = new Vector2(34, 85), trailClearanceMetres = 4f,
                    species = List(Mega("forest_rock_wall", 3, 8f), Mega("granite_cliff", 1.5f, 10f), Mega("sharp_cliff_2", 1, 8f), Mega("mossy_rock_formation", 1.5f, 4f))
                },
                new EcosystemLayer
                {
                    // Talus: broken rock collects at the foot of cliffs.
                    id = "talus", densityPer100m2 = 2.5f, minSpacing = 1.4f, footprintRadius = 0.3f, includeMargin = true,
                    forestInterior = 1, forestEdge = 1, openGround = 1,
                    nearLayer = "cliff-faces", nearDistance = new Vector2(1f, 10f), nearStrength = 0.9f,
                    scaleRange = new Vector2(0.5f, 1.8f), alignToSlope = 0.9f, sinkFraction = new Vector2(0.15f, 0.35f),
                    slopeDegrees = new Vector2(0, 45), trailClearanceMetres = 1.5f,
                    species = List(Mega("mossy_forest_boulder_2", 2, 1f), Mega("lichened_forest_boulder_1", 2, 0.8f), Species("rock_moss_set_02", 2, split: true), Species("sf_stone_pack", 2, height: 0.6f, split: true, filter: "Mid"))
                },
                new EcosystemLayer
                {
                    // Low bedrock slabs and boulder groups on the forest floor.
                    id = "outcrop-slabs", densityPer100m2 = 0.05f, minSpacing = 12f, footprintRadius = 3f, includeMargin = true,
                    forestInterior = 1, forestEdge = 0.7f, openGround = 0.3f, moistureAffinity = -0.2f,
                    clusterScaleMetres = 60, clusterStrength = 0.7f, scaleRange = new Vector2(0.7f, 1.4f), alignToSlope = 0.8f,
                    sinkFraction = new Vector2(0.05f, 0.2f), slopeDegrees = new Vector2(0, 40), trailClearanceMetres = 4f,
                    species = List(Mega("forest_rock_formation_1", 1, 0.6f), Mega("forest_rock_formation_2", 1, 0.9f),
                        Mega("forest_rock_formation_3", 1, 0.6f), Mega("icelandic_rock_formation_2", 1, 1f),
                        Mega("nordic_boulder_large_1", 1, 3f), Mega("nordic_boulder_large_3", 1, 3.5f))
                },
                // ---- Woody structure
                new EcosystemLayer
                {
                    id = "canopy", densityPer100m2 = 3.4f, minSpacing = 3.6f, footprintRadius = 0.8f, crownRadius = 7.2f,
                    includeMargin = true, forestInterior = 1, forestEdge = 0.33f, openGround = 0, moistureAffinity = 0.10f,
                    clusterScaleMetres = 45, clusterStrength = 0.22f, scaleRange = new Vector2(0.76f, 1.28f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 3.5f,
                    leanDegrees = 4f, crownSpread = 0.2f,
                    species = List(Species("oak-tree-6468dd4d3eb240ef902b9057d9913606", 3, height: 19),
                        Species("sf_beech_tree", 3, height: 22), Species("sf_linden_tree", 2, height: 20),
                        Species("elm-tree-f36443d3e59946bfa38b3f5cb90ea5fa", 1.5f, height: 21),
                        Species("birch-tree-aa842dffd9654d33b8b91170ce83c172", 1.5f, height: 17))
                },
                new EcosystemLayer
                {
                    id = "edge-trees", densityPer100m2 = 1.4f, minSpacing = 2.8f, footprintRadius = 0.5f, crownRadius = 2.2f,
                    includeMargin = true, forestInterior = 0.08f, forestEdge = 1, openGround = 0, habitatOffset = 0.02f,
                    clusterScaleMetres = 18, clusterStrength = 0.5f, scaleRange = new Vector2(0.8f, 1.25f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 2.5f,
                    leanDegrees = 6f, crownSpread = 0.25f,
                    species = List(Species("tree_small_02", 2), Species("juniper-e74c7156984542c2a4cdf6ce8a0c8e96", 1, height: 4.5f),
                        Species("pc_horse_chestnut_a", 1f), Species("pc_horse_chestnut_b", 0.5f))
                },
                new EcosystemLayer
                {
                    // Midstorey: field maple, alder and hazel between the canopy and the shrub layer.
                    id = "midstory", densityPer100m2 = 1.6f, minSpacing = 3f, footprintRadius = 0.35f, crownRadius = 2.5f,
                    includeMargin = true, forestInterior = 0.8f, forestEdge = 1, openGround = 0.05f, shadeAffinity = -0.15f,
                    moistureAffinity = 0.15f, clusterScaleMetres = 14, clusterStrength = 0.5f, scaleRange = new Vector2(0.75f, 1.2f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 2.2f,
                    leanDegrees = 6f, crownSpread = 0.25f,
                    species = List(Species("sf_maple_pack", 2, height: 8, split: true, filter: "Acer_medium,Acer_small", foliage: "Cluster_Mat"),
                        Species("sf_maple_pack", 1, height: 9, split: true, filter: "Acer_medium", foliage: "Cluster_Mat"), Species("sf_hazel_bush", 0.5f, height: 3.5f),
                        Species("sf_hazel_bush", 1.5f, height: 4.5f))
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
                    forestInterior = 0.10f, forestEdge = 1, openGround = 0.03f, habitatOffset = 0.11f, shadeAffinity = -0.35f,
                    clusterScaleMetres = 12, clusterStrength = 0.6f, scaleRange = new Vector2(0.8f, 1.35f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 1.8f,
                    leanDegrees = 6f, crownSpread = 0.3f,
                    species = List(Species("shrub_01", 1, split: true), Species("shrub_02", 1, split: true),
                        Species("shrub_03", 1, split: true), Species("shrub_04", 1))
                },
                new EcosystemLayer
                {
                    // Dwarf shrubs of the forest floor: bilberry and lingonberry carpets in light shade.
                    id = "berry-carpet", densityPer100m2 = 6f, minSpacing = 0.8f,
                    forestInterior = 1, forestEdge = 0.8f, openGround = 0.05f, shadeAffinity = 0.2f, moistureAffinity = -0.1f,
                    clusterScaleMetres = 14, clusterStrength = 0.85f, scaleRange = new Vector2(0.8f, 1.3f),
                    slopeDegrees = new Vector2(0, 36), trailClearanceMetres = 1.2f,
                    species = List(Plant("shrub_bilberry", 2), Plant("shrub_lingonberry", 1.5f), Plant("shrub_elderberry", 0.5f))
                },
                new EcosystemLayer
                {
                    // Evergreen, shade-tolerant understory shrubs keep the forest green below the canopy.
                    id = "evergreen-understory", densityPer100m2 = 0.9f, minSpacing = 2.5f, footprintRadius = 0.5f,
                    forestInterior = 1, forestEdge = 0.5f, openGround = 0, shadeAffinity = 0.3f, moistureAffinity = 0.1f,
                    clusterScaleMetres = 16, clusterStrength = 0.6f, scaleRange = new Vector2(0.8f, 1.3f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 2f,
                    species = List(Species("pc_orange_blossom_a", 2), Species("pc_orange_blossom_b", 1))
                },
                new EcosystemLayer
                {
                    // Bramble thickets colonise light: canopy gaps, forest edges, clearings.
                    id = "brambles", densityPer100m2 = 3f, minSpacing = 1f, footprintRadius = 0.3f,
                    forestInterior = 0.6f, forestEdge = 1, openGround = 0.15f, shadeAffinity = -0.6f,
                    clusterScaleMetres = 15, clusterStrength = 0.85f, scaleRange = new Vector2(0.8f, 1.4f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 1.6f,
                    species = List(Species("pc_dewberry_a", 1))
                },
                new EcosystemLayer
                {
                    // Shrub willows only where water collects.
                    id = "willow-hollows", densityPer100m2 = 1.5f, minSpacing = 1.5f, footprintRadius = 0.3f,
                    forestInterior = 0.4f, forestEdge = 0.8f, openGround = 0.4f, moistureAffinity = 1f,
                    clusterScaleMetres = 12, clusterStrength = 0.6f, scaleRange = new Vector2(0.8f, 1.3f),
                    slopeDegrees = new Vector2(0, 20), trailClearanceMetres = 1.6f,
                    species = List(Species("pc_rosemary_willow_a", 1), Species("pc_rosemary_willow_b", 1),
                        Species("pc_rosemary_willow_c", 1))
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
                        Species("tree_stump_01", 1), Species("tree_stump_02", 1),
                        Species("sf_mossy_log_old", 1.2f, height: 0.7f), Species("sf_mossy_log_med", 1.2f, height: 0.6f),
                        Plant("log_mossy", 1.5f), Plant("log_mossy_tree", 1.5f), Plant("tree_fallen_1", 1), Plant("tree_fallen_2", 1), Plant("tree_fallen_large_1", 0.7f), Plant("tree_uprooted_medium", 0.7f), Plant("stump_mossy", 1.5f), Plant("stump_broken", 1), Plant("log_birch", 1))
                },
                new EcosystemLayer
                {
                    id = "debris", densityPer100m2 = 6f, minSpacing = 0.9f, ignoreFootprints = true,
                    forestInterior = 1, forestEdge = 0.5f, openGround = 0,
                    nearLayer = "deadwood", nearDistance = new Vector2(0.3f, 4f), nearStrength = 0.75f,
                    scaleRange = new Vector2(0.8f, 1.3f), alignToSlope = 1f, sinkFraction = new Vector2(0f, 0.1f),
                    slopeDegrees = new Vector2(0, 40), trailClearanceMetres = 1.2f,
                    species = List(Species("bark_debris_01", 2, split: true), Species("dry_branches_medium_01", 2, split: true),
                        Plant("branch_mossy_1", 1.5f), Plant("branch_mossy_2", 1.5f))
                },
                new EcosystemLayer
                {
                    // Fungi fruit in small clusters on and beside decaying wood, in moist shade.
                    id = "fungi", densityPer100m2 = 5f, minSpacing = 0.35f, ignoreFootprints = true,
                    forestInterior = 1, forestEdge = 0.4f, openGround = 0, moistureAffinity = 0.5f, shadeAffinity = 0.3f,
                    nearLayer = "deadwood", nearDistance = new Vector2(0f, 2.5f), nearStrength = 0.85f,
                    clusterScaleMetres = 3, clusterStrength = 0.9f, scaleRange = new Vector2(0.7f, 1.4f), alignToSlope = 0.6f,
                    slopeDegrees = new Vector2(0, 40), trailClearanceMetres = 1f,
                    species = List(Species("sf_mushroom_cep", 2, height: 0.14f), Species("sf_fly_agaric", 1, height: 0.2f),
                        Plant("mushroom_scatter", 2), Plant("mushroom_bolete", 1.5f), Plant("mushroom_wild_1", 1), Plant("mushroom_wild_2", 1), Plant("mushroom_wild_3", 1))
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
                    species = List(Mega("mossy_forest_boulder_1", 2, 1.8f), Mega("mossy_forest_boulder_2", 2, 1.4f),
                        Mega("lichened_forest_boulder_1", 1.5f, 1f), Mega("lichened_forest_boulder_2", 1.5f, 1.3f),
                        Species("boulder_01", 1), Species("rock_moss_set_01", 2, split: true), Species("rock_07", 1))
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
                    species = List(Species("fern_02", 1, split: true), Species("sf_fern_carpet", 1, height: 0.45f),
                        Species("pc_male_fern_a", 0.3f), Species("pc_male_fern_b", 0.3f),
                        Plant("fern_bracken", 2), Plant("fern_lady", 2), Plant("fern_1", 1), Plant("fern_2", 1), Plant("fern_common", 1), Plant("fern_beech", 1), Plant("fern_silvery_glade", 1), Plant("fern_silver_lady", 1))
                },
                new EcosystemLayer
                {
                    // Polypody grows on and around mossy rock.
                    id = "rock-ferns", densityPer100m2 = 12f, minSpacing = 0.5f, ignoreFootprints = true,
                    forestInterior = 1, forestEdge = 0.6f, openGround = 0.1f, moistureAffinity = 0.4f, shadeAffinity = 0.3f,
                    nearLayer = "boulders", nearDistance = new Vector2(0f, 2.5f), nearStrength = 0.8f,
                    clusterScaleMetres = 5, clusterStrength = 0.6f, scaleRange = new Vector2(0.8f, 1.3f), alignToSlope = 0.8f,
                    slopeDegrees = new Vector2(0, 50), trailClearanceMetres = 1f,
                    species = List(Species("pc_polypody_fern_a", 1), Species("pc_polypody_fern_b", 1), Species("pc_polypody_fern_c", 1),
                        Species("pc_polypody_fern_d", 1), Species("pc_polypody_fern_e", 1), Species("pc_polypody_fern_f", 1))
                },
                new EcosystemLayer
                {
                    // Ground ivy spreads around big trunks in shade.
                    id = "ivy", densityPer100m2 = 5f, minSpacing = 1.1f, ignoreFootprints = true,
                    forestInterior = 1, forestEdge = 0.5f, openGround = 0, shadeAffinity = 0.5f,
                    nearLayer = "canopy", nearDistance = new Vector2(0.8f, 5f), nearStrength = 0.6f,
                    clusterScaleMetres = 8, clusterStrength = 0.7f, scaleRange = new Vector2(0.8f, 1.4f), alignToSlope = 0.8f,
                    slopeDegrees = new Vector2(0, 40), trailClearanceMetres = 1.2f,
                    species = List(Species("pc_ivy_a", 1), Species("pc_ivy_b", 1), Species("pc_ivy_c", 0.6f))
                },
                new EcosystemLayer
                {
                    // Foxglove flowers where light reaches the floor: gaps, edges, clearings.
                    id = "foxglove", densityPer100m2 = 1.5f, minSpacing = 0.8f,
                    forestInterior = 0.6f, forestEdge = 1, openGround = 0.2f, shadeAffinity = -0.7f,
                    clusterScaleMetres = 12, clusterStrength = 0.85f, scaleRange = new Vector2(0.75f, 1.25f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 1.2f,
                    species = List(Species("sf_foxglove", 1, height: 1.3f))
                },
                new EcosystemLayer
                {
                    id = "edge-lupine", densityPer100m2 = 1.2f, minSpacing = 0.9f,
                    forestInterior = 0.05f, forestEdge = 1, openGround = 0.5f, shadeAffinity = -0.5f,
                    clusterScaleMetres = 15, clusterStrength = 0.85f, scaleRange = new Vector2(0.8f, 1.2f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 1.2f,
                    species = List(Species("pc_lupine_a", 2), Species("pc_lupine_b", 1), Species("pc_lupine_c", 1))
                },
                new EcosystemLayer
                {
                    // Wood sorrel, periwinkle and lesser celandine carpet moist, shaded floor.
                    id = "forest-herbs", renderMode = EcosystemRenderMode.TerrainDetail, densityPer100m2 = 300f, minSpacing = 0.4f,
                    forestInterior = 1, forestEdge = 0.5f, openGround = 0, shadeAffinity = 0.6f, moistureAffinity = 0.45f,
                    clusterScaleMetres = 6, clusterStrength = 0.65f, scaleRange = new Vector2(1.4f, 2.4f), alignToSlope = 0.6f,
                    slopeDegrees = new Vector2(0, 36), trailClearanceMetres = 1.1f,
                    species = List(Species("shrub_sorrel_01", 3, split: true), Species("periwinkle_plant", 1, split: true),
                        Species("celandine_01", 0.6f, split: true),
                        Plant("sorrel_wood", 2), Plant("sorrel_violet", 1), Plant("flower_lily_valley", 1))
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
            // The fringe takes the open side of the same stand boundary as edge-trees and shrubs.
            layers.Add(new EcosystemLayer
            {
                id = "forest-fringe", renderMode = EcosystemRenderMode.TerrainDetail,
                densityPer100m2 = 290f, minSpacing = 0.4f, habitatOffset = 0.29f,
                forestInterior = 0, forestEdge = 1, openGround = 0, shadeAffinity = -0.4f,
                clusterScaleMetres = 12f, clusterStrength = 0.38f, slopeDegrees = new Vector2(0, 35),
                trailClearanceMetres = 1.5f, scaleRange = new Vector2(0.95f, 1.45f),
                species = List(Plant("grass_tall_2", 2), Plant("grass_cocksfoot", 1),
                    Plant("grass_rough_meadow", 1))
            });
            profile.Configure("Forest", "Meadow", stands, layers);
            profile.SetRequiredSurfaces("Forest");
            profile.SetBiomeBlendRange(new Vector2(0.15f, 0.85f));
        }

        public const string PlainsProfilePath = Folder + "/CentralPlains.asset";
        public const string ReliefPath = Folder + "/IslandRelief.asset";

        /// <summary>The island-wide landform rules (created once, then edited in the Inspector).</summary>
        public static IslandReliefSettings EnsureRelief()
        {
            WorldAssetFiles.EnsureFolder(Folder);
            var relief = AssetDatabase.LoadAssetAtPath<IslandReliefSettings>(ReliefPath);
            if (relief) return relief;
            relief = ScriptableObject.CreateInstance<IslandReliefSettings>();
            AssetDatabase.CreateAsset(relief, ReliefPath);
            AssetDatabase.SaveAssets();
            return relief;
        }

        /// <summary>Review slices for the Central Plains and the snow plateau, on real v005 ground.</summary>
        public static EcosystemSlice EnsureBiomeSlice(string kind, bool reset)
        {
            WorldAssetFiles.EnsureFolder(Folder);
            bool snow = kind == "Snow";
            if (!snow && kind != "Plains") throw new ArgumentException("Unknown slice kind " + kind);
            var profile = snow
                ? EnsureProfile(SnowProfilePath, reset, ConfigureSnowPlateau)
                : EnsureProfile(PlainsProfilePath, reset, ConfigureCentralPlains);
            string path = Folder + (snow ? "/SnowPlateauSlice.asset" : "/CentralPlainsSlice.asset");
            var slice = AssetDatabase.LoadAssetAtPath<EcosystemSlice>(path);
            if (!slice || reset)
            {
                if (!slice)
                {
                    slice = ScriptableObject.CreateInstance<EcosystemSlice>();
                    AssetDatabase.CreateAsset(slice, path);
                }
                slice.profile = profile;
                slice.centerXZ = snow ? new Vector2(600, 4000) : new Vector2(-1600, -850);
                slice.coreSizeMetres = snow ? 300 : 280;
                slice.marginMetres = 160;
                slice.detailCellMetres = 0.55f;
                slice.trailWidthMetres = snow ? 2.6f : 2.4f;
                slice.validateEyeLevelCameras = snow;
                slice.trail = new List<Vector2>
                {
                    new Vector2(-170, -40), new Vector2(-110, -10), new Vector2(-60, -25), new Vector2(-10, 5),
                    new Vector2(45, 30), new Vector2(100, 15), new Vector2(170, 45)
                };
                EditorUtility.SetDirty(slice);
            }
            AssetDatabase.SaveAssets();
            return slice;
        }
        public const string SnowProfilePath = Folder + "/SnowPlateau.asset";
        public const string WorldPlanPath = Folder + "/WorldPlan.asset";

        /// <summary>
        /// The v005 world plan: forest, plains and snow ecosystems, each gated to its own biome masks, baked into the
        /// mission-route cells (snow plateau → Central Plains → capital) plus the Eastern Forest cells.
        /// </summary>
        public static EcosystemWorldPlan EnsureWorldPlan(bool reset)
        {
            var profiles = EnsureProfiles(reset);
            var plan = AssetDatabase.LoadAssetAtPath<EcosystemWorldPlan>(WorldPlanPath);
            if (!plan || reset)
            {
                if (!plan)
                {
                    plan = ScriptableObject.CreateInstance<EcosystemWorldPlan>();
                    AssetDatabase.CreateAsset(plan, WorldPlanPath);
                }
                plan.profiles = new List<EcosystemProfile>(profiles);
                plan.cells = new List<Vector2Int>();
                for (int z = 3; z <= 6; z++)
                    for (int x = 3; x <= 4; x++)
                        plan.cells.Add(new Vector2Int(x, z));
                plan.cells.Add(new Vector2Int(5, 4));
                plan.cells.Add(new Vector2Int(6, 4));
                EditorUtility.SetDirty(plan);
            }
            AssetDatabase.SaveAssets();
            return plan;
        }

        internal static EcosystemProfile[] EnsureProfiles(bool reset) => new[]
        {
            EnsureProfile(ProfilePath, reset, ConfigureEasternForestEdge),
            EnsureProfile(PlainsProfilePath, reset, ConfigureCentralPlains),
            EnsureProfile(SnowProfilePath, reset, ConfigureSnowPlateau)
        };

        private static EcosystemProfile EnsureProfile(string path, bool reset, System.Action<EcosystemProfile> configure)
        {
            var profile = AssetDatabase.LoadAssetAtPath<EcosystemProfile>(path);
            if (profile && !reset) return profile;
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<EcosystemProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            configure(profile);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        /// <summary>
        /// Central Plains: open meadow parkland. Groves and lone veteran trees, hedgerow shrubs along grove margins,
        /// sparse glacial boulders, dense grass with flower drifts.
        /// </summary>
        private static void ConfigureCentralPlains(EcosystemProfile profile)
        {
            var stands = new EcosystemStandSettings
            {
                patchScaleMetres = 195, octaves = 2, biomeInfluence = 0.48f, forestBias = -0.035f,
                shadedAspectInfluence = 0.075f, hollowInfluence = 0.12f, moistureInfluence = 0.12f,
                edgeSoftness = 0.08f, trailClearingMetres = 6, trailClearingFeatherMetres = 9
            };
            var layers = new List<EcosystemLayer>
            {
                // ---- Landforms first.
                new EcosystemLayer
                {
                    // Granite tors and lone crags: landmarks standing out of the open plain.
                    id = "tors", densityPer100m2 = 0.012f, minSpacing = 30f, footprintRadius = 5f, includeMargin = true,
                    forestInterior = 0.2f, forestEdge = 0.6f, openGround = 1, moistureAffinity = -0.5f,
                    clusterScaleMetres = 150, clusterStrength = 0.85f, scaleRange = new Vector2(0.7f, 1.5f), alignToSlope = 0.2f,
                    sinkFraction = new Vector2(0.05f, 0.15f), slopeDegrees = new Vector2(0, 35), trailClearanceMetres = 8f,
                    species = List(Mega("granite_rock_2", 2, 6f), Mega("sharp_granite", 2, 5.5f), Mega("granite_rocks", 1.5f, 3.5f),
                        Mega("granite_cliff", 1, 9f), Mega("nordic_boulder_large_1", 1.5f, 3.5f), Mega("nordic_boulder_large_3", 1.5f, 4f))
                },
                new EcosystemLayer
                {
                    id = "groves", densityPer100m2 = 3.2f, minSpacing = 4.6f, footprintRadius = 0.9f, crownRadius = 6.8f,
                    includeMargin = true, forestInterior = 1, forestEdge = 0.5f, openGround = 0, clusterScaleMetres = 25, clusterStrength = 0.4f,
                    scaleRange = new Vector2(0.55f, 1.35f), slopeDegrees = new Vector2(0, 32), trailClearanceMetres = 3.5f,
                    leanDegrees = 4f, crownSpread = 0.2f,
                    species = List(Species("oak-tree-6468dd4d3eb240ef902b9057d9913606", 3, height: 18),
                        Species("sf_linden_tree", 2, height: 19), Species("elm-tree-f36443d3e59946bfa38b3f5cb90ea5fa", 1, height: 20),
                        Species("pc_horse_chestnut_b", 1), Species("sf_maple_pack", 2, height: 15, split: true, filter: "Acer_large", foliage: "Cluster_Mat"))
                },
                new EcosystemLayer
                {
                    // Parkland: lone, spreading veterans standing in open meadow.
                    id = "lone-trees", densityPer100m2 = 0.065f, minSpacing = 5.5f, footprintRadius = 1f, crownRadius = 8f,
                    includeMargin = true,
                    forestInterior = 0, forestEdge = 0.2f, openGround = 1, scaleRange = new Vector2(0.6f, 1.35f), clusterScaleMetres = 53, clusterStrength = 1f, clusterThreshold = 0.56f,
                    slopeDegrees = new Vector2(0, 25), trailClearanceMetres = 4f,
                    leanDegrees = 5f, crownSpread = 0.25f,
                    species = List(Species("oak-tree-6468dd4d3eb240ef902b9057d9913606", 2, height: 16),
                        Species("sf_linden_tree", 1, height: 17), Species("pc_lombardy_poplar_a", 1, height: 22),
                        Species("sf_maple_pack", 1, height: 13, split: true, filter: "Acer_large", foliage: "Cluster_Mat"))
                },
                new EcosystemLayer
                {
                    // Midstorey: field maple, alder and hazel between the canopy and the shrub layer.
                    id = "grove-midstory", densityPer100m2 = 1.6f, minSpacing = 3f, footprintRadius = 0.35f, crownRadius = 2.5f,
                    includeMargin = true, forestInterior = 0.8f, forestEdge = 1, openGround = 0.03f, shadeAffinity = -0.15f,
                    moistureAffinity = 0.15f, clusterScaleMetres = 14, clusterStrength = 0.5f, scaleRange = new Vector2(0.75f, 1.2f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 2.2f,
                    leanDegrees = 6f, crownSpread = 0.25f,
                    species = List(Species("sf_maple_pack", 2, height: 8, split: true, filter: "Acer_medium,Acer_small", foliage: "Cluster_Mat"),
                        Species("sf_maple_pack", 1, height: 9, split: true, filter: "Acer_medium", foliage: "Cluster_Mat"), Species("sf_hazel_bush", 0.5f, height: 3.5f),
                        Species("sf_hazel_bush", 1.5f, height: 4.5f))
                },
                new EcosystemLayer
                {
                    id = "hedgerows", densityPer100m2 = 3.5f, minSpacing = 1.6f, footprintRadius = 0.4f,
                    forestInterior = 0.3f, forestEdge = 1, openGround = 0.05f, shadeAffinity = -0.3f,
                    clusterScaleMetres = 20, clusterStrength = 0.8f, scaleRange = new Vector2(0.8f, 1.4f),
                    slopeDegrees = new Vector2(0, 32), trailClearanceMetres = 1.8f,
                    leanDegrees = 6f, crownSpread = 0.3f,
                    species = List(Species("shrub_01", 1, split: true), Species("shrub_02", 1, split: true),
                        Species("shrub_03", 1, split: true), Species("shrub_04", 1), Species("pc_dewberry_a", 1.5f),
                        Species("juniper-e74c7156984542c2a4cdf6ce8a0c8e96", 0.6f, height: 3f),
                        Plant("shrub_elderberry", 2), Plant("shrub_blackberry", 2), Plant("shrub_boxwood", 1))
                },
                new EcosystemLayer
                {
                    id = "grove-deadwood", densityPer100m2 = 0.2f, minSpacing = 5f, footprintRadius = 0.6f,
                    forestInterior = 1, forestEdge = 0.3f, openGround = 0, scaleRange = new Vector2(0.85f, 1.2f),
                    alignToSlope = 0.85f, sinkFraction = new Vector2(0.05f, 0.15f), slopeDegrees = new Vector2(0, 32),
                    species = List(Species("tree_stump_01", 1), Species("tree_stump_02", 1), Species("dead_tree_trunk_02", 1),
                        Plant("stump_mossy", 1), Plant("log_mossy", 1), Plant("tree_fallen_2", 0.7f))
                },
                new EcosystemLayer
                {
                    // Glacial erratics: rare, clustered, mostly in open ground.
                    id = "erratics", densityPer100m2 = 0.12f, minSpacing = 6f, footprintRadius = 1.2f,
                    forestInterior = 0.3f, forestEdge = 0.5f, openGround = 1, clusterScaleMetres = 32, clusterStrength = 1f, clusterThreshold = 0.50f,
                    scaleRange = new Vector2(0.7f, 1.6f), alignToSlope = 0.6f, sinkFraction = new Vector2(0.15f, 0.35f),
                    slopeDegrees = new Vector2(0, 40), trailClearanceMetres = 2.5f,
                    species = List(Mega("mossy_forest_boulder_1", 2, 1.6f), Mega("mossy_forest_boulder_2", 2, 1.3f),
                        Mega("lichened_forest_boulder_1", 1.5f, 0.9f), Mega("lichened_forest_boulder_2", 1.5f, 1.2f),
                        Mega("nordic_boulder_large_2", 1, 1.8f), Mega("granite_rock_1", 1, 0.6f), Mega("granite_rock_3", 1, 0.4f),
                        Species("boulder_01", 0.5f), Species("rock_moss_set_01", 1, split: true),
                        Species("sf_weathered_stone", 1, height: 1.4f), Species("sf_pinewood_stone", 1, height: 1.6f),
                        Species("sf_stone_pack", 2, height: 1.5f, split: true, filter: "Big,BIG"))
                },
                new EcosystemLayer
                {
                    id = "stones", densityPer100m2 = 1.2f, minSpacing = 1.4f, footprintRadius = 0.15f,
                    forestInterior = 0.4f, forestEdge = 0.4f, openGround = 0.4f,
                    nearLayer = "erratics", nearDistance = new Vector2(0.8f, 7f), nearStrength = 0.98f,
                    scaleRange = new Vector2(0.8f, 1.4f), alignToSlope = 0.9f, sinkFraction = new Vector2(0.1f, 0.25f),
                    slopeDegrees = new Vector2(0, 45), trailClearanceMetres = 1.2f,
                    species = List(Species("sf_stone_pack", 2, height: 0.6f, split: true, filter: "Mid"),
                        Species("sf_stone_pack", 1, height: 0.25f, split: true, filter: "Small"), Species("stone_01", 1), Species("rock_09", 1))
                },
                new EcosystemLayer
                {
                    id = "grove-ferns", densityPer100m2 = 10f, minSpacing = 0.8f,
                    forestInterior = 1, forestEdge = 0.4f, openGround = 0, shadeAffinity = 0.4f, moistureAffinity = 0.6f,
                    clusterScaleMetres = 9, clusterStrength = 0.55f, scaleRange = new Vector2(0.8f, 1.3f),
                    slopeDegrees = new Vector2(0, 36),
                    species = List(Species("fern_02", 1, split: true), Species("sf_fern_carpet", 1, height: 0.45f),
                        Plant("fern_bracken", 2), Plant("fern_lady", 1))
                },
                new EcosystemLayer
                {
                    // Flowering shrubs: yellow bush lupine (broom-like) and pink tamarisk in drifts on dry open ground.
                    id = "flowering-shrubs", densityPer100m2 = 0.9f, minSpacing = 1.8f, footprintRadius = 0.35f,
                    forestInterior = 0, forestEdge = 0.7f, openGround = 1, moistureAffinity = -0.3f,
                    clusterScaleMetres = 22, clusterStrength = 0.9f, scaleRange = new Vector2(0.8f, 1.3f),
                    slopeDegrees = new Vector2(0, 30), trailClearanceMetres = 1.8f,
                    species = List(Species("pc_yellow_lupine_a", 2), Species("pc_yellow_lupine_b", 2),
                        Species("pc_tamarisk_a", 1, height: 2.6f), Species("pc_tamarisk_b", 1, height: 2.2f))
                },
                new EcosystemLayer
                {
                    // Reeds and cattails where water collects in hollows.
                    id = "reeds", densityPer100m2 = 9f, minSpacing = 0.5f,
                    forestInterior = 0.2f, forestEdge = 0.6f, openGround = 1, moistureAffinity = 1f,
                    clusterScaleMetres = 10, clusterStrength = 0.95f, scaleRange = new Vector2(0.8f, 1.3f),
                    slopeDegrees = new Vector2(0, 10), trailClearanceMetres = 1.2f,
                    species = List(Species("sf_reed_pack", 3, height: 1.9f, split: true),
                        Species("sf_cattail", 1.5f, height: 1.5f, split: true, filter: "_01"),
                        Plant("reed_giant", 2), Plant("reed_grass", 2), Plant("rush_toad", 1.5f), Plant("willow_downy", 0.6f), Plant("willow_silver_downy", 0.6f))
                },
                new EcosystemLayer
                {
                    id = "flowers-warm", densityPer100m2 = 14f, minSpacing = 0.35f,
                    forestInterior = 0, forestEdge = 0.5f, openGround = 1, moistureAffinity = -0.2f,
                    clusterScaleMetres = 18, clusterStrength = 0.97f, scaleRange = new Vector2(0.9f, 1.4f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 1.1f,
                    species = List(Plant("flower_poppy", 3), Plant("flower_goldenrod", 1), Plant("flower_yellow", 1.5f),
                        Species("flower_gazania", 1, split: true), Species("flower_ursinia", 1, split: true))
                },
                new EcosystemLayer
                {
                    id = "flowers-white", densityPer100m2 = 14f, minSpacing = 0.35f,
                    forestInterior = 0, forestEdge = 0.7f, openGround = 1,
                    clusterScaleMetres = 22, clusterStrength = 0.97f, scaleRange = new Vector2(0.9f, 1.4f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 1.1f,
                    species = List(Plant("flower_chamomile", 2), Plant("flower_white_everlasting", 1.5f), Plant("flower_windflower", 1),
                        Species("daisies-c914e2eb8bab46e0b60b891aa4b125fe", 1, height: 0.35f), Species("flower_heliophila", 1, split: true))
                },
                new EcosystemLayer
                {
                    id = "flowers-cool", densityPer100m2 = 10f, minSpacing = 0.4f,
                    forestInterior = 0, forestEdge = 0.8f, openGround = 1, moistureAffinity = 0.3f,
                    clusterScaleMetres = 26, clusterStrength = 0.97f, scaleRange = new Vector2(0.9f, 1.3f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 1.1f,
                    species = List(Plant("flower_blue_lupin", 2), Species("sf_flower_lungwort", 1, height: 0.45f),
                        Species("sf_flower_purple_patch", 1, height: 0.4f), Plant("flower_sea_thrift", 1),
                        Species("pc_lupine_a", 0.6f), Species("sf_foxglove", 0.4f, height: 1.2f))
                },
                new EcosystemLayer
                {
                    id = "dry-shrubs", densityPer100m2 = 0.6f, minSpacing = 2.5f, footprintRadius = 0.3f,
                    forestInterior = 0, forestEdge = 0.3f, openGround = 1, moistureAffinity = -0.8f,
                    clusterScaleMetres = 30, clusterStrength = 0.9f, scaleRange = new Vector2(0.7f, 1.3f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 1.5f, leanDegrees = 6f, crownSpread = 0.3f,
                    species = List(Plant("shrub_dead_1", 1), Plant("shrub_dead_2", 1))
                },
                new EcosystemLayer
                {
                    id = "meadow-weeds", densityPer100m2 = 5f, minSpacing = 0.6f,
                    forestInterior = 0, forestEdge = 0.8f, openGround = 1, clusterScaleMetres = 9, clusterStrength = 0.6f,
                    scaleRange = new Vector2(0.9f, 1.4f), slopeDegrees = new Vector2(0, 34), trailEdgeAffinity = 0.7f,
                    trailClearanceMetres = 1f,
                    species = List(Species("sf_undergrowth_pack", 1, height: 0.5f, split: true, filter: "Lactuca,Plantain,Dandelion"),
                        Species("sf_clover", 1, height: 0.18f, split: true, filter: "clover"),
                        Plant("weeds", 1.5f), Plant("weed_dock", 1), Plant("weed_ribwort", 1), Plant("weed_narrow_plantain", 1), Plant("weed_dandelion", 1), Plant("weed_hemp_nettle", 0.7f), Plant("herb_green", 1))
                },
                new EcosystemLayer
                {
                    // Tall seeding grass in stands; flattened near trails, absent under closed groves.
                    id = "tall-grass", renderMode = EcosystemRenderMode.TerrainDetail, densityPer100m2 = 320f, minSpacing = 0.4f,
                    forestInterior = 0.05f, forestEdge = 0.8f, openGround = 1, shadeAffinity = -0.5f, moistureAffinity = 0.2f,
                    clusterScaleMetres = 14, clusterStrength = 0.75f, scaleRange = new Vector2(0.9f, 1.4f),
                    slopeDegrees = new Vector2(0, 34), trailClearanceMetres = 2f,
                    species = List(Plant("grass_tall_1", 2), Plant("grass_tall_2", 2), Plant("grass_tall_3", 2), Plant("grass_wild_1", 1),
                        Plant("grass_wild_2", 1), Plant("grass_wild_3", 1), Plant("grass_wild_4", 1), Plant("grass_cocksfoot", 1.5f),
                        Plant("grass_rough_meadow", 1.5f), Plant("grass_velvet", 1), Plant("grass_wheat", 1),
                        Species("sf_grass_tall_pack", 1, split: true, group: "Grass_tall"))
                },
                new EcosystemLayer
                {
                    // Sun-dried grass on dry swells: straw-coloured patches that break the green.
                    id = "dry-grass", renderMode = EcosystemRenderMode.TerrainDetail, densityPer100m2 = 220f, minSpacing = 0.4f,
                    forestInterior = 0, forestEdge = 0.4f, openGround = 1, moistureAffinity = -0.9f,
                    clusterScaleMetres = 35, clusterStrength = 0.9f, scaleRange = new Vector2(0.8f, 1.3f),
                    slopeDegrees = new Vector2(0, 38),
                    species = List(Plant("grass_dry", 2), Plant("grass_tufted", 1.5f), Plant("grass_dallis", 1))
                },
                new EcosystemLayer
                {
                    id = "meadow-grass", renderMode = EcosystemRenderMode.TerrainDetail, densityPer100m2 = 1100f, minSpacing = 0.32f,
                    forestInterior = 0.1f, forestEdge = 0.7f, openGround = 1, shadeAffinity = -0.45f,
                    clusterScaleMetres = 10, clusterStrength = 0.3f, scaleRange = new Vector2(1.0f, 1.6f),
                    slopeDegrees = new Vector2(0, 38),
                    species = List(Plant("grass_clumps_1", 2), Plant("grass_clumps_2", 2), Plant("grass_clumps_3", 2), Plant("grass_clumps_4", 2),
                        Plant("grass_1", 1.5f), Plant("grass_2", 1.5f), Plant("grass_3", 1.5f), Plant("clover_varieties", 1),
                        Plant("clovers", 1), Plant("clover_burr", 0.7f), Species("sf_grass_clumps", 1, split: true))
                },
                new EcosystemLayer
                {
                    id = "grove-herbs", renderMode = EcosystemRenderMode.TerrainDetail, densityPer100m2 = 220f, minSpacing = 0.4f,
                    forestInterior = 1, forestEdge = 0.4f, openGround = 0, shadeAffinity = 0.5f, moistureAffinity = 0.4f,
                    clusterScaleMetres = 6, clusterStrength = 0.65f, scaleRange = new Vector2(1.4f, 2.4f), alignToSlope = 0.6f,
                    slopeDegrees = new Vector2(0, 36),
                    species = List(Species("shrub_sorrel_01", 3, split: true), Species("periwinkle_plant", 1, split: true))
                },
            };
            profile.Configure("Forest", "Meadow", stands, layers);
            profile.SetRequiredSurfaces("Meadow");
            profile.SetBiomeBlendRange(new Vector2(0.15f, 0.85f));
        }

        /// <summary>
        /// Snow plateau: subalpine to alpine. Spruce clumps and krummholz only at the treeline (Tundra), open snow
        /// fields with drifts and ice above, frost-shattered outcrops and scree everywhere, sparse tundra grass and moss.
        /// </summary>
        private static void ConfigureSnowPlateau(EcosystemProfile profile)
        {
            // Snow taiga: closed spruce/fir stands with a younger midstorey, open snowfields between them,
            // wind-stunted krummholz on exposed edges, standing and fallen deadwood, grey granite under snow.
            var stands = new EcosystemStandSettings
            {
                patchScaleMetres = 110, octaves = 3, biomeInfluence = 0f, forestBias = 0.03f,
                shadedAspectInfluence = 0.055f, hollowInfluence = 0.09f, moistureInfluence = 0.08f,
                edgeSoftness = 0.09f, trailClearingMetres = 6, trailClearingFeatherMetres = 8
            };
            var layers = new List<EcosystemLayer>
            {
                // ---- Landforms first: everything smaller keeps out of their footprint.
                new EcosystemLayer
                {
                    // Glacial ice: scanned ice cliffs blown up into seracs and ice walls, with generated spires between.
                    id = "ice-formations", requiredSurfaces = "Snow", densityPer100m2 = 0.03f, minSpacing = 18f,
                    footprintRadius = 7f, includeMargin = true, forestInterior = 0, forestEdge = 0.3f, openGround = 1,
                    clusterScaleMetres = 150, clusterStrength = 0.8f, scaleRange = new Vector2(0.7f, 1.7f), alignToSlope = 0.3f,
                    sinkFraction = new Vector2(0.05f, 0.15f), slopeDegrees = new Vector2(0, 25), trailClearanceMetres = 9f,
                    species = Join(new[] { Mega("large_ice_cliff", 3, 16f) }, Megas("ice_cliff_", 8, 8, 11f),
                        Landforms(LandformGenerator.Kind.IceSpires, 4, 1.5f))
                },
                new EcosystemLayer
                {
                    // Snow hills and embankments: wind-built ridges that break the snowfield.
                    id = "snow-landforms", requiredSurfaces = "Snow", densityPer100m2 = 0.035f, minSpacing = 16f, footprintRadius = 5f,
                    includeMargin = true, forestInterior = 0, forestEdge = 0.5f, openGround = 1,
                    clusterScaleMetres = 90, clusterStrength = 0.6f, scaleRange = new Vector2(0.8f, 2f), alignToSlope = 0.8f,
                    sinkFraction = new Vector2(0.15f, 0.35f), slopeDegrees = new Vector2(0, 28), trailClearanceMetres = 6f,
                    species = Join(new[] { Mega("huge_snow_hill", 2, 4.5f), Mega("snow_hill", 2, 6f) }, Megas("snow_embankment_", 3, 3, 2.2f))
                },
                new EcosystemLayer
                {
                    // Crags: scanned granite and tundra cliffs rising out of snow and forest.
                    id = "crags", densityPer100m2 = 0.012f, minSpacing = 30f, footprintRadius = 7f, includeMargin = true,
                    forestInterior = 0.5f, forestEdge = 0.9f, openGround = 1, moistureAffinity = -0.4f,
                    clusterScaleMetres = 120, clusterStrength = 0.8f, scaleRange = new Vector2(0.8f, 1.5f), alignToSlope = 0.2f,
                    sinkFraction = new Vector2(0.05f, 0.15f), slopeDegrees = new Vector2(0, 50), trailClearanceMetres = 8f,
                    species = List(Mega("massive_tundra_rock_formation", 2, 10f), Mega("granite_cliff", 2, 16f),
                        Mega("sharp_cliff_1", 1.5f, 12f), Mega("sharp_cliff_2", 1.5f, 11f), Mega("nordic_coastal_cliff_massive_2", 1, 18f),
                        Mega("nordic_coastal_cliff_massive_3", 1, 16f), Species("mountainside", 1, height: 14f))
                },
                new EcosystemLayer
                {
                    // Cliff faces: scanned rock walls set into every steep riser and gully wall.
                    id = "cliff-faces", requiredSurfaces = "Snow,Tundra,Rock", densityPer100m2 = 0.043f, minSpacing = 15f, footprintRadius = 4f, includeMargin = true,
                    forestInterior = 1, forestEdge = 1, openGround = 1, scaleRange = new Vector2(0.7f, 1.5f), alignToSlope = 0.35f,
                    sinkFraction = new Vector2(0.34f, 0.55f), slopeDegrees = new Vector2(33, 78), trailClearanceMetres = 8f,
                    ridgeAffinity = 0.72f, clusterScaleMetres = 75, clusterStrength = 0.72f,
                    species = List(Mega("granite_cliff", 2, 12f), Mega("sharp_cliff_1", 2, 10f), Mega("sharp_cliff_2", 2, 9f), Mega("nordic_coastal_cliff_massive_3", 1, 14f), Mega("massive_tundra_rock_formation", 1, 8f), Mega("large_ice_cliff", 1, 12f))
                },
                new EcosystemLayer
                {
                    // Talus: broken rock collects at the foot of cliffs.
                    id = "talus", requiredSurfaces = "Snow,Tundra,Rock", densityPer100m2 = 2.5f, minSpacing = 1.4f, footprintRadius = 0.3f, includeMargin = true,
                    forestInterior = 1, forestEdge = 1, openGround = 1,
                    nearLayer = "cliff-faces", nearDistance = new Vector2(1f, 10f), nearStrength = 0.9f,
                    scaleRange = new Vector2(0.5f, 1.8f), alignToSlope = 0.9f, sinkFraction = new Vector2(0.15f, 0.35f),
                    slopeDegrees = new Vector2(0, 45), trailClearanceMetres = 1.5f,
                    species = List(Mega("snowy_rocks_pile", 2, 1.2f), Mega("tundra_boulder", 2, 1.2f), Mega("icelandic_boulder_2", 1, 1.4f), Species("sf_stone_pack", 2, height: 0.7f, split: true, filter: "Mid"))
                },
                new EcosystemLayer
                {
                    id = "taiga-canopy", densityPer100m2 = 2.6f, minSpacing = 4f, footprintRadius = 0.7f, crownRadius = 4f,
                    includeMargin = true, forestInterior = 1, forestEdge = 0.4f, openGround = 0.02f,
                    clusterScaleMetres = 25, clusterStrength = 0.4f, scaleRange = new Vector2(0.55f, 1.4f),
                    slopeDegrees = new Vector2(0, 38), trailClearanceMetres = 3f,
                    leanDegrees = 3f, crownSpread = 0.15f,
                    species = List(Species("pc_norway_spruce_a", 2, height: 19), Species("pc_norway_spruce_b", 2, height: 21),
                        Species("pc_norway_spruce_c", 1.5f, height: 18), Species("pc_black_spruce_a", 1, height: 15),
                        Species("pc_mountain_hemlock_a", 1, height: 17), Species("pc_mountain_hemlock_b", 1, height: 16),
                        Species("sf_fir_pack", 2, height: 16, split: true, filter: "Large"),
                        Species("sf_pine_pack", 1.5f, height: 18, split: true, filter: "Pine_big,Pine_large"),
                        Species("spruce-a50a5df3164246a5af97992cec33a143", 1, height: 14))
                },
                new EcosystemLayer
                {
                    // Midstorey: young conifers and mountain birch fill the stand and its edge.
                    id = "taiga-midstory", densityPer100m2 = 2.2f, minSpacing = 2.6f, footprintRadius = 0.4f, crownRadius = 2f,
                    includeMargin = true, forestInterior = 0.8f, forestEdge = 1, openGround = 0.12f, shadeAffinity = -0.2f,
                    clusterScaleMetres = 14, clusterStrength = 0.55f, scaleRange = new Vector2(0.45f, 1.4f),
                    slopeDegrees = new Vector2(0, 40), trailClearanceMetres = 2.2f,
                    leanDegrees = 5f, crownSpread = 0.2f,
                    species = List(Species("sf_fir_pack", 2, height: 7, split: true, filter: "Medium,Small"),
                        Species("sf_pine_pack", 2, height: 8, split: true, filter: "Pine_medium,Pine_small"),
                        Species("sf_conifer_pack", 1.5f, height: 9, split: true, filter: "FirTree,NobleFir,PineTree"),
                        Species("birch-tree-aa842dffd9654d33b8b91170ce83c172", 0.8f, height: 8))
                },
                new EcosystemLayer
                {
                    // Krummholz: stunted conifers and juniper on exposed edges and open snow.
                    id = "krummholz", densityPer100m2 = 1.6f, minSpacing = 2f, footprintRadius = 0.35f,
                    forestInterior = 0.3f, forestEdge = 1, openGround = 0.35f, clusterScaleMetres = 12, clusterStrength = 0.75f,
                    scaleRange = new Vector2(0.6f, 1.1f), slopeDegrees = new Vector2(0, 45), trailClearanceMetres = 1.8f,
                    leanDegrees = 8f, crownSpread = 0.3f,
                    species = List(Species("sf_mountain_pine", 1.5f, height: 3.5f), Species("fir_sapling", 1.5f, split: true),
                        Species("pine_sapling_small", 1, split: true), Species("juniper-e74c7156984542c2a4cdf6ce8a0c8e96", 1.5f, height: 1.6f),
                        Species("sf_conifer_pack", 1, height: 1.6f, split: true, filter: "ConiferousShrub,Sapling"),
                        Species("sf_pine_pack", 1, height: 2.2f, split: true, filter: "Pine_sapling"),
                        Plant("birch_dwarf", 1.5f), Plant("willow_dwarf", 1), Plant("bearberry_alpine", 1))
                },
                new EcosystemLayer
                {
                    id = "snags", densityPer100m2 = 0.14f, minSpacing = 9f, footprintRadius = 0.4f,
                    forestInterior = 1, forestEdge = 0.6f, openGround = 0.05f, scaleRange = new Vector2(0.8f, 1.2f),
                    slopeDegrees = new Vector2(0, 38), trailClearanceMetres = 3f,
                    species = List(Species("sf_dead_pine", 1, height: 11),
                        Species("sf_conifer_pack", 1, height: 10, split: true, filter: "Dead Tree"),
                        Plant("tree_dead_tundra", 1.5f, 9f), Plant("tree_dead_1", 1, 10f))
                },
                new EcosystemLayer
                {
                    id = "fallen-logs", densityPer100m2 = 0.45f, minSpacing = 5f, footprintRadius = 0.5f,
                    forestInterior = 1, forestEdge = 0.5f, openGround = 0.05f,
                    nearLayer = "taiga-canopy", nearDistance = new Vector2(2f, 12f), nearStrength = 0.4f,
                    scaleRange = new Vector2(0.85f, 1.2f), alignToSlope = 0.9f, sinkFraction = new Vector2(0.15f, 0.3f),
                    slopeDegrees = new Vector2(0, 35), trailClearanceMetres = 2f,
                    species = List(Species("sf_fallen_pine_a", 1, height: 0.5f), Species("sf_fallen_pine_b", 1, height: 0.5f),
                        Species("sf_conifer_pack", 1, height: 0.7f, split: true, filter: "Dead Log"), Species("dead_tree_trunk", 0.7f),
                        Plant("pine_fallen", 1.5f), Plant("tree_nordic_fallen", 1.5f), Plant("log_nordic_large", 1))
                },
                new EcosystemLayer
                {
                    id = "snowy-stumps", densityPer100m2 = 0.35f, minSpacing = 4f, footprintRadius = 0.4f,
                    forestInterior = 0.6f, forestEdge = 1, openGround = 0.3f, clusterScaleMetres = 20, clusterStrength = 0.6f,
                    scaleRange = new Vector2(0.7f, 1.3f), alignToSlope = 0.8f, sinkFraction = new Vector2(0.05f, 0.2f),
                    slopeDegrees = new Vector2(0, 35), trailClearanceMetres = 2f,
                    species = List(Species("sf_snowy_stump_a", 1, height: 0.9f), Species("sf_snowy_stump_b", 1, height: 0.8f),
                        Species("tree_stump_02", 0.6f))
                },
                new EcosystemLayer
                {
                    // Bedrock outcrops and frost-split cliff blocks, mostly on breaks of slope.
                    id = "outcrops", densityPer100m2 = 0.32f, minSpacing = 9f, footprintRadius = 2.2f, ridgeAffinity = 0.55f,
                    forestInterior = 0.5f, forestEdge = 0.8f, openGround = 1, moistureAffinity = -0.4f,
                    clusterScaleMetres = 60, clusterStrength = 0.8f, scaleRange = new Vector2(0.7f, 1.8f),
                    alignToSlope = 0.5f, sinkFraction = new Vector2(0.2f, 0.4f), slopeDegrees = new Vector2(4, 65),
                    trailClearanceMetres = 3f,
                    species = List(Species("rock_face_02", 1), Species("rock_face_01", 1), Species("sf_icy_cliff_rock", 1.5f, height: 4f),
                        Species("sf_conifer_pack", 1.5f, split: true, filter: "BoulderOutcrop"))
                },
                new EcosystemLayer
                {
                    // Boulder fields on open snow: big blocks in clusters, every size from 3 m blocks to knee-high stones.
                    id = "boulder-fields", densityPer100m2 = 1.3f, minSpacing = 2.6f, footprintRadius = 0.9f,
                    forestInterior = 0.35f, forestEdge = 0.8f, openGround = 1, moistureAffinity = -0.2f,
                    clusterScaleMetres = 35, clusterStrength = 0.9f, scaleRange = new Vector2(0.45f, 2.2f),
                    alignToSlope = 0.6f, sinkFraction = new Vector2(0.15f, 0.4f), slopeDegrees = new Vector2(0, 50),
                    trailClearanceMetres = 2.5f,
                    species = List(Mega("tundra_boulder", 3, 1.8f), Mega("icelandic_boulder_1", 2, 1.6f), Mega("icelandic_boulder_2", 2, 2f),
                        Mega("icelandic_boulder_3", 2, 2.2f), Mega("snowy_rocks_pile", 2, 1.5f),
                        Species("sf_stone_pack", 2, height: 1.8f, split: true, filter: "Big,BIG"),
                        Species("sf_weathered_stone", 1, height: 1.3f), Species("sf_pinewood_stone", 1, height: 1.5f),
                        Species("sf_snowy_rock_w041", 2, height: 1.1f), Species("sf_snowy_rock_01", 1.5f, height: 0.8f),
                        Species("sf_conifer_pack", 1.5f, split: true, filter: "BoulderMossyLarge,BoulderPlainLarge"),
                        Species("boulder_01", 0.7f), Species("rock_07", 0.7f))
                },
                new EcosystemLayer
                {
                    id = "rubble", densityPer100m2 = 7f, minSpacing = 0.8f, footprintRadius = 0.12f,
                    forestInterior = 0.3f, forestEdge = 0.7f, openGround = 1,
                    nearLayer = "boulder-fields", nearDistance = new Vector2(0.6f, 7f), nearStrength = 0.75f,
                    clusterScaleMetres = 18, clusterStrength = 0.6f, scaleRange = new Vector2(0.5f, 1.6f),
                    alignToSlope = 0.9f, sinkFraction = new Vector2(0.15f, 0.35f), slopeDegrees = new Vector2(0, 55),
                    trailClearanceMetres = 1f,
                    species = List(Species("sf_stone_pack", 3, height: 0.7f, split: true, filter: "Mid"),
                        Species("sf_stone_pack", 2, height: 0.3f, split: true, filter: "Small"),
                        Species("stone_01", 1), Species("rock_09", 1), Species("rock_moss_set_02", 1, split: true))
                },
                new EcosystemLayer
                {
                    // Ice: blocks heaved from frozen meltwater, in groups on open flat snow.
                    id = "ice", requiredSurfaces = "Snow", densityPer100m2 = 0.35f, minSpacing = 3.5f, footprintRadius = 0.8f,
                    forestInterior = 0, forestEdge = 0.3f, openGround = 1, moistureAffinity = 0.5f,
                    clusterScaleMetres = 40, clusterStrength = 0.95f, scaleRange = new Vector2(0.5f, 2f),
                    alignToSlope = 0.7f, sinkFraction = new Vector2(0.2f, 0.45f), slopeDegrees = new Vector2(0, 25),
                    trailClearanceMetres = 2f,
                    species = List(Species("sf_ice_glacier", 1.2f, height: 2.4f),
                        Species("ice-cluster-free-4d2271f8bf7f400e9a5c8f10812a32de", 1, height: 1.6f),
                        Species("ice-cluster2-free-eb83bbed188e47bf9910b08e41e2956b", 1, height: 1.4f))
                },
                new EcosystemLayer
                {
                    // Wind-packed snow heaped against rock and on open fields.
                    id = "snow-mounds", requiredSurfaces = "Snow", densityPer100m2 = 0.5f, minSpacing = 5f,
                    forestInterior = 0.2f, forestEdge = 0.7f, openGround = 1,
                    nearLayer = "boulder-fields", nearDistance = new Vector2(1f, 6f), nearStrength = 0.5f,
                    clusterScaleMetres = 30, clusterStrength = 0.6f, scaleRange = new Vector2(0.7f, 2f),
                    alignToSlope = 1f, sinkFraction = new Vector2(0.35f, 0.6f), slopeDegrees = new Vector2(0, 30),
                    trailClearanceMetres = 2f,
                    species = List(Mega("rocky_snow_pile_1", 2, 1.6f), Mega("rocky_snow_pile_2", 2, 0.9f), Mega("snow_clump", 1, 0.8f),
                        Species("sf_rocky_snow_pile", 1, height: 0.7f), Species("sf_snow_pile", 1, height: 1f),
                        Species("snowdrift-9406ed9ed45c4e07b7381e6becb79631", 0.5f, height: 1f))
                },
                new EcosystemLayer
                {
                    id = "tundra-grass", requiredSurfaces = "Tundra,Snow", renderMode = EcosystemRenderMode.TerrainDetail,
                    densityPer100m2 = 140f, minSpacing = 0.4f, forestInterior = 0.5f, forestEdge = 0.8f, openGround = 1,
                    clusterScaleMetres = 8, clusterStrength = 0.6f, scaleRange = new Vector2(0.7f, 1.2f), alignToSlope = 0.6f,
                    slopeDegrees = new Vector2(0, 40),
                    species = List(Plant("grass_tundra", 2), Plant("grass_cotton", 1), Species("grass_bermuda_01", 0.5f, split: true))
                },
            };
            profile.Configure("Forest", "Meadow", stands, layers);
            profile.SetRequiredSurfaces("Snow,Tundra");
            profile.SetSnowCover(0.75f);
        }

        public static EcosystemGroundPalette EnsureGroundPalette()
        {
            string path = Folder + "/GroundPalette.asset";
            var palette = AssetDatabase.LoadAssetAtPath<EcosystemGroundPalette>(path);
            if (palette) return palette;

            string folder = Folder + "/Layers";
            WorldAssetFiles.EnsureFolder(folder);
            TerrainLayer Surface(string id) =>
                AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/MochiGrove/World/Authoring/v005/Surfaces/" + id + ".terrainlayer")
                ?? throw new FileNotFoundException("Missing v005 terrain layer " + id);

            var meadow = Surface("Meadow");
            TerrainLayer Grass(string name, Vector4 tint, float tileMetres)
            {
                string layerPath = folder + "/" + name + ".terrainlayer";
                var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
                if (layer) return layer;
                layer = UnityEngine.Object.Instantiate(meadow);
                layer.diffuseRemapMax = tint;
                layer.tileSize = Vector2.one * tileMetres;
                AssetDatabase.CreateAsset(layer, layerPath);
                return layer;
            }

            palette = ScriptableObject.CreateInstance<EcosystemGroundPalette>();
            palette.snow = Surface("Snow");
            palette.rock = Surface("Rock");
            palette.arid = Surface("Arid");
            palette.sand = Surface("Sand");
            palette.tundra = Surface("Tundra");
            // TODO(author): initial ground matching against the staged grass assets, for visual review.
            palette.dryGrass = Grass("MeadowDry", new Vector4(0.62f, 0.56f, 0.48f, 1f), 6.4f);
            palette.freshGrass = Grass("MeadowFresh", new Vector4(0.52f, 0.60f, 0.52f, 1f), 5f);
            palette.dampGrass = Grass("MeadowDamp", new Vector4(0.42f, 0.49f, 0.44f, 1f), 8.1f);
            palette.litter = Ground(folder, "Litter", "forest_leaves_02/forest_leaves_02_diffuse_2k.jpg",
                "forest_leaves_02/forest_leaves_02_nor_gl_2k.png", 3.2f, new Vector4(0.62f, 0.6f, 0.5f, 1f));
            palette.moss = Ground(folder, "Moss", "Moss001/Moss001_2K-JPG_Color.jpg",
                "Moss001/Moss001_2K-JPG_NormalGL.jpg", 2.6f, Vector4.one);
            palette.trail = Ground(folder, "TrailSoil", "forest_floor/forest_floor_diff_2k.jpg",
                "forest_floor/forest_floor_nor_gl_2k.png", 2.4f, new Vector4(0.9f, 0.85f, 0.78f, 1f));
            AssetDatabase.CreateAsset(palette, path);
            return palette;
        }

        private static TerrainLayer Ground(string folder, string name, string albedo, string normal, float tile, Vector4 tint)
        {
            string path = folder + "/" + name + ".terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer) return layer;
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

        private static EcosystemSpecies SpeciesAt(string assetPath, float weight, float height = 0)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath)
                        ?? throw new FileNotFoundException("Ecosystem model is missing: " + assetPath);
            return new EcosystemSpecies { model = model, weight = weight, targetHeightMetres = height };
        }

        /// <summary>Megascans plant pack: every VarA/VarB/VarC in the glTF is a variant; real-world size unless height is set.</summary>
        private static EcosystemSpecies Plant(string slug, float weight, float height = 0)
        {
            string folder = "Assets/ThirdParty/Megascans/" + slug;
            string file = Directory.GetFiles(folder, "*.gltf", SearchOption.AllDirectories).Concat(
                    Directory.GetFiles(folder, "*.glb", SearchOption.AllDirectories)).FirstOrDefault()
                ?? throw new FileNotFoundException("No model in " + folder);
            var species = SpeciesAt(file.Replace('\\', '/'), weight, height);
            species.splitVariants = true;
            return species;
        }

        private static EcosystemSpecies Mega(string slug, float weight, float height) =>
            SpeciesAt("Assets/ThirdParty/Megascans/" + slug + "/" + slug + ".glb", weight, height);

        private static EcosystemSpecies[] Megas(string prefix, int count, float weight, float height) =>
            Enumerable.Range(1, count).Select(i => Mega(prefix + i, weight / count, height)).ToArray();

        private static EcosystemSpecies[] Landforms(LandformGenerator.Kind kind, int variants, float weight) =>
            LandformGenerator.Ensure(kind, variants).ConvertAll(path => SpeciesAt(path, weight / variants)).ToArray();

        private static List<EcosystemSpecies> Join(params EcosystemSpecies[][] groups)
        {
            var result = new List<EcosystemSpecies>();
            foreach (var group in groups) result.AddRange(group);
            return result;
        }

        private static List<EcosystemSpecies> List(params EcosystemSpecies[] species) => new List<EcosystemSpecies>(species);

        private static EcosystemSpecies Species(string folder, float weight, float height = 0, bool split = false, string filter = "",
            string group = "", string foliage = "")
        {
            string directory = Models + folder;
            string file = null;
            foreach (string candidate in Directory.GetFiles(directory))
                if (candidate.EndsWith(".gltf") || candidate.EndsWith(".glb")) { file = candidate.Replace('\\', '/'); break; }
            var model = file == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(file);
            if (!model) throw new FileNotFoundException("Ecosystem model is missing or not imported: " + directory);
            return new EcosystemSpecies { model = model, weight = weight, targetHeightMetres = height, splitVariants = split, variantFilter = filter,
                variantGroup = group, foliageMaterials = foliage };
        }
    }
}
