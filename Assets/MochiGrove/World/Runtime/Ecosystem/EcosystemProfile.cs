using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.World.Runtime.Ecosystem
{
    /// <summary>
    /// Authoring rules for one ecosystem (e.g. a temperate broadleaf forest bordering a meadow).
    /// Layers are evaluated in list order; earlier layers (canopy) constrain later ones (understory, ground cover).
    /// </summary>
    [CreateAssetMenu(menuName = "MochiGrove/World/Ecosystem Profile", fileName = "EcosystemProfile")]
    public sealed class EcosystemProfile : ScriptableObject
    {
        [SerializeField] private string surfaceForest = "Forest";
        [SerializeField] private string surfaceOpen = "Meadow";
        [Tooltip("Comma-separated source surfaces this ecosystem lives on (e.g. Forest, or Snow,Tundra). Empty = everywhere.")]
        [SerializeField] private string requiredSurfaces = "";
        [SerializeField, Tooltip("Source weight at which the biome fades in and reaches full density.")]
        private Vector2 biomeBlendRange = new Vector2(0.12f, 0.4f);
        [Tooltip("0..1 snow lying on upward-facing leaves, bark and rock for every species of this ecosystem.")]
        [SerializeField, Range(0, 1)] private float snowCover;
        [SerializeField] private EcosystemStandSettings stands = new EcosystemStandSettings();
        [SerializeField] private List<EcosystemLayer> layers = new List<EcosystemLayer>();

        /// <summary>Source biome mask whose weight pushes the stand field toward forest.</summary>
        public string SurfaceForest => surfaceForest;
        /// <summary>Source biome mask whose weight pushes the stand field toward open ground.</summary>
        public string SurfaceOpen => surfaceOpen;
        /// <summary>Biome gate shared by every layer that does not set its own.</summary>
        public string RequiredSurfaces => requiredSurfaces;
        public Vector2 BiomeBlendRange => biomeBlendRange;
        public void SetBiomeBlendRange(Vector2 range) => biomeBlendRange = range;

        public void SetRequiredSurfaces(string surfaces) => requiredSurfaces = surfaces ?? "";
        public float SnowCover => snowCover;
        public void SetSnowCover(float amount) => snowCover = Mathf.Clamp01(amount);
        public EcosystemStandSettings Stands => stands;
        public IReadOnlyList<EcosystemLayer> Layers => layers;

        public void Configure(string forest, string open, EcosystemStandSettings standSettings, IEnumerable<EcosystemLayer> layerRules)
        {
            surfaceForest = forest;
            surfaceOpen = open;
            stands = standSettings ?? throw new ArgumentNullException(nameof(standSettings));
            layers = new List<EcosystemLayer>(layerRules);
            Validate();
        }

        public void Validate()
        {
            if (biomeBlendRange.x < 0 || biomeBlendRange.y > 1 || !(biomeBlendRange.x < biomeBlendRange.y))
                throw new InvalidOperationException("Invalid ecosystem biome blend range.");
            stands.Validate();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var layer in layers)
            {
                layer.Validate();
                if (!string.IsNullOrEmpty(layer.nearLayer) && !ids.Contains(layer.nearLayer))
                    throw new InvalidOperationException($"Layer {layer.Id} associates with {layer.nearLayer}, which must be an earlier layer.");
                if (!ids.Add(layer.Id)) throw new InvalidOperationException("Duplicate ecosystem layer id: " + layer.Id);
            }
        }
    }

    /// <summary>
    /// Mid-scale structure: where forest stands, edges and clearings occur. The biome masks only give a smooth regional
    /// gradient, so this field creates readable stands, forest edges and open glades on top of it.
    /// </summary>
    [Serializable]
    public sealed class EcosystemStandSettings
    {
        [Tooltip("Typical size of a forest stand / clearing, in metres.")]
        public float patchScaleMetres = 150f;
        [Range(1, 5)] public int octaves = 3;
        [Tooltip("How strongly the regional biome mask shifts the forest/open balance.")]
        public float biomeInfluence = 1.1f;
        [Tooltip("Positive values favour forest everywhere.")]
        public float forestBias;
        [Min(0)] public float shadedAspectInfluence;
        [Min(0)] public float hollowInfluence;
        [Min(0)] public float moistureInfluence;
        [Tooltip("Half-width of the forest edge band in stand-noise units (smaller = sharper edge).")]
        [Range(0.01f, 0.4f)] public float edgeSoftness = 0.09f;
        [Tooltip("Forest is pushed back this far from trails, in metres.")]
        public float trailClearingMetres = 7f;
        public float trailClearingFeatherMetres = 10f;

        public void Validate()
        {
            if (patchScaleMetres <= 1 || edgeSoftness <= 0 || trailClearingMetres < 0 || trailClearingFeatherMetres <= 0)
                throw new InvalidOperationException("Invalid ecosystem stand settings.");
        }
    }

    public enum EcosystemRenderMode
    {
        /// <summary>One placed object per instance (trees, rocks, shrubs): exact positions, colliders possible.</summary>
        Instances,
        /// <summary>Density painted into GPU-instanced terrain details (grass, small ground cover): millions, no colliders.</summary>
        TerrainDetail
    }

    [Serializable]
    public sealed class EcosystemLayer
    {
        public string id = "layer";
        public EcosystemRenderMode renderMode = EcosystemRenderMode.Instances;
        [Tooltip("Comma-separated source surfaces for this layer; empty uses the profile's surfaces.")]
        public string requiredSurfaces = "";
        public List<EcosystemSpecies> species = new List<EcosystemSpecies>();

        [Header("Density")]
        [Tooltip("Instances per 100 m² where habitat suitability is 1.")]
        public float densityPer100m2 = 1f;
        [Tooltip("Minimum distance between two instances of this layer.")]
        public float minSpacing = 2f;
        [Tooltip("Solid radius (trunk, rock body). Later layers keep out of it; 0 = never blocks others.")]
        public float footprintRadius;
        [Tooltip("Shade radius cast by this layer for later layers (crown radius). 0 = casts no shade.")]
        public float crownRadius;
        [Tooltip("Also populate the margin around the core slice (for big, distant-readable layers).")]
        public bool includeMargin;

        [Header("Habitat (0..1 preference)")]
        [Range(0, 1)] public float forestInterior = 1f;
        [Range(0, 1)] public float forestEdge = 1f;
        [Range(0, 1)] public float openGround = 1f;
        [Tooltip("Positive values move the habitat band towards the open side of a stand.")]
        [Range(-0.5f, 0.5f)] public float habitatOffset;
        [Tooltip("-1 avoids shade under earlier crowns, +1 seeks it.")]
        [Range(-1, 1)] public float shadeAffinity;
        public Vector2 slopeDegrees = new Vector2(0, 30);
        public float trailClearanceMetres = 1.5f;

        [Header("Ecology")]
        [Tooltip("-1 prefers dry convex ground, +1 prefers moist hollows.")]
        [Range(-1, 1)] public float moistureAffinity;
        [Tooltip("How strongly convex crests are preferred over hollows.")]
        [Range(0, 1)] public float ridgeAffinity;
        [Tooltip("Association with an earlier layer (roots near trunks, debris near deadwood, scree near boulders).")]
        public string nearLayer = "";
        public Vector2 nearDistance = new Vector2(0, 3);
        [Tooltip("1 = only inside the association distance, 0 = association ignored.")]
        [Range(0, 1)] public float nearStrength;
        [Tooltip("Orient instances away from the associated object (e.g. roots radiating from a trunk).")]
        public bool faceAwayFromNear;
        [Tooltip("Allow placement inside earlier solid footprints (roots, moss, debris at a trunk base).")]
        public bool ignoreFootprints;
        [Tooltip("Boost just outside trail clearance: disturbance-loving plants (nettles, weeds).")]
        [Range(0, 1)] public float trailEdgeAffinity;

        [Header("Clustering")]
        [Tooltip("Size of clumps in metres. 0 disables clustering.")]
        public float clusterScaleMetres;
        [Range(0, 1)] public float clusterStrength;
        [Tooltip("Noise threshold where clumps begin. Higher values concentrate them into fewer patches.")]
        [Range(0.2f, 0.65f)] public float clusterThreshold = 0.38f;

        [Header("Transform")]
        public Vector2 scaleRange = new Vector2(0.85f, 1.15f);
        [Tooltip("Random lean away from vertical, degrees (trees and shrubs are rarely perfectly upright).")]
        public float leanDegrees;
        [Tooltip("Horizontal scale varies independently of height by up to this fraction (broad vs slender crowns).")]
        [Range(0, 0.5f)] public float crownSpread;
        [Range(0, 1)] public float alignToSlope;
        [Tooltip("Fraction of the model height pushed below ground (rocks, logs).")]
        public Vector2 sinkFraction = Vector2.zero;

        public string Id => id;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(id)) throw new InvalidOperationException("Ecosystem layer needs an id.");
            if (species == null || species.Count == 0) throw new InvalidOperationException("Ecosystem layer has no species: " + id);
            if (densityPer100m2 < 0 || minSpacing <= 0.05f || footprintRadius < 0 || crownRadius < 0 ||
                slopeDegrees.x > slopeDegrees.y || scaleRange.x <= 0 || scaleRange.x > scaleRange.y ||
                clusterScaleMetres < 0 || sinkFraction.x > sinkFraction.y || nearDistance.x > nearDistance.y)
                throw new InvalidOperationException("Invalid ecosystem layer settings: " + id);
            foreach (var entry in species) entry.Validate(id);
        }
    }

    [Serializable]
    public sealed class EcosystemSpecies
    {
        [Tooltip("Imported model (glTF/FBX prefab).")]
        public GameObject model;
        [Tooltip("Treat each child of the model as its own variant (Poly Haven and asset packs put variants side by side).")]
        public bool splitVariants;
        [Tooltip("Comma-separated name fragments: keep only variants whose name contains one (e.g. Large,Medium). Empty = all.")]
        public string variantFilter = "";
        [Tooltip("Name of a child group whose children are the variants (packs that group variants, e.g. Grass_tall).")]
        public string variantGroup = "";
        [Tooltip("Comma-separated exact material names to treat as leaf cards when the importer loses their leaf settings.")]
        public string foliageMaterials = "";
        [SerializeField] private List<EcosystemReactiveSlot> reactiveSlots = new();

        public IReadOnlyList<EcosystemReactiveSlot> ReactiveSlots => reactiveSlots;

        public float weight = 1f;
        [Tooltip("Normalised height in metres before the layer scale range. 0 keeps the model's real-world size.")]
        public float targetHeightMetres;

        public void Validate(string layer)
        {
            if (!model) throw new InvalidOperationException("Ecosystem species without a model in layer " + layer);
            if (weight <= 0 || targetHeightMetres < 0) throw new InvalidOperationException("Invalid species settings in layer " + layer);
        }
    }
}
