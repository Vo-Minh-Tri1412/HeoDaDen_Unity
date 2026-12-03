using System;

namespace MochiGrove.PlayerMap.Runtime.Knowledge
{
    /// <summary>Data for a disclosed kind. Timings use simulation ticks and error uses metres.</summary>
    public sealed class KnowledgeKindDefinition
    {
        public string Id { get; }
        public string NameKey { get; }
        public MapAffiliation Affiliation { get; }
        public MapIcon Icon { get; }
        public string IconId { get; }
        public string RequiredSpeciesId { get; }
        public bool IsMobile { get; }
        public long StaleAtTicks { get; }
        public long MapUntilTicks { get; }
        public float DriftMetersPerSecond { get; }
        public float RadiusCapMeters { get; }

        public KnowledgeKindDefinition(string id, string nameKey, MapAffiliation affiliation, MapIcon icon,
            string iconId, bool isMobile, long staleAtTicks, long mapUntilTicks, float driftMetersPerSecond,
            float radiusCapMeters, string requiredSpeciesId = null)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(nameKey) ||
                string.IsNullOrWhiteSpace(iconId) || !Enum.IsDefined(typeof(MapAffiliation), affiliation) ||
                !Enum.IsDefined(typeof(MapIcon), icon) || staleAtTicks <= 0 || mapUntilTicks <= staleAtTicks ||
                !float.IsFinite(driftMetersPerSecond) || driftMetersPerSecond < 0 ||
                !float.IsFinite(radiusCapMeters) || radiusCapMeters <= 0 ||
                (affiliation == MapAffiliation.Wildlife && string.IsNullOrWhiteSpace(requiredSpeciesId)))
                throw new ArgumentException("Invalid map knowledge kind.", nameof(id));

            Id = id;
            NameKey = nameKey;
            Affiliation = affiliation;
            Icon = icon;
            IconId = iconId;
            RequiredSpeciesId = requiredSpeciesId;
            IsMobile = isMobile;
            StaleAtTicks = staleAtTicks;
            MapUntilTicks = mapUntilTicks;
            DriftMetersPerSecond = driftMetersPerSecond;
            RadiusCapMeters = radiusCapMeters;
        }
    }
}
