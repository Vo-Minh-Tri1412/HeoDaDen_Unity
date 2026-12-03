using System;
using System.Collections.Generic;
using System.Linq;

namespace MochiGrove.Audio.Runtime
{
    public sealed class AcousticCatalog
    {
        private readonly Dictionary<string, AcousticProfile> profiles = new(StringComparer.Ordinal);
        private readonly Dictionary<string, bool> backgroundKinds = new(StringComparer.Ordinal);
        private readonly FootfallDefinition[] footfalls;
        private readonly AmbienceDefinition[] ambience;
        private readonly Dictionary<(string Profile, string First, string Second), ImpactDefinition> impacts = new();

        public AcousticCatalog(IEnumerable<AcousticProfile> profiles, IEnumerable<FootfallDefinition> footfalls,
            IEnumerable<ImpactDefinition> impacts, IEnumerable<AmbienceDefinition> ambience, float maxRangeMeters)
        {
            if (!AcousticValue.NonNegative(maxRangeMeters) || maxRangeMeters == 0)
                throw new ArgumentOutOfRangeException(nameof(maxRangeMeters));

            foreach (var profile in profiles)
            {
                if (profile == null || profile.RangeMeters > maxRangeMeters || !this.profiles.TryAdd(profile.Id, profile))
                    throw new ArgumentException("Out-of-range or duplicate acoustic profile.", nameof(profiles));
                if (!backgroundKinds.TryAdd(profile.TraceKindId, profile.Background) &&
                    backgroundKinds[profile.TraceKindId] != profile.Background)
                    throw new ArgumentException("Background and event traces require distinct kinds.", nameof(profiles));
            }

            this.footfalls = footfalls.OrderByDescending(row => row.Specificity)
                .ThenByDescending(row => row.Priority).ToArray();
            this.ambience = ambience.OrderByDescending(row => row.Specificity)
                .ThenByDescending(row => row.Priority).ToArray();

            for (int i = 0; i < this.footfalls.Length; i++)
            {
                var row = this.footfalls[i];
                RequireMode(row.ProfileId, sustained: false);
                for (int j = i + 1; j < this.footfalls.Length; j++)
                {
                    var other = this.footfalls[j];
                    if (row.Specificity == other.Specificity && row.Priority == other.Priority && row.Overlaps(other))
                        throw new ArgumentException("Ambiguous footfall definitions.", nameof(footfalls));
                }
            }

            foreach (var row in impacts)
            {
                RequireMode(row.ProfileId, sustained: false);
                if (!this.impacts.TryAdd((row.ImpactProfileId, row.FirstMaterialId, row.SecondMaterialId), row) ||
                    (row.Symmetric && row.FirstMaterialId != row.SecondMaterialId &&
                     !this.impacts.TryAdd((row.ImpactProfileId, row.SecondMaterialId, row.FirstMaterialId), row)))
                    throw new ArgumentException("Duplicate material pair.", nameof(impacts));
            }

            for (int i = 0; i < this.ambience.Length; i++)
            {
                var row = this.ambience[i];
                if (!RequireMode(row.ProfileId, sustained: true).Background)
                    throw new ArgumentException("Ambience requires a background profile.", nameof(ambience));
                for (int j = i + 1; j < this.ambience.Length; j++)
                {
                    var other = this.ambience[j];
                    if (row.Specificity == other.Specificity && row.Priority == other.Priority && row.Overlaps(other))
                        throw new ArgumentException("Ambiguous ambience definitions.", nameof(ambience));
                }
            }
        }

        public bool TryProfile(string id, out AcousticProfile profile)
        {
            profile = null;
            return id != null && profiles.TryGetValue(id, out profile);
        }

        public bool TryImpact(string id, string first, string second, out ImpactDefinition definition) =>
            impacts.TryGetValue((id, first, second), out definition);

        public bool IsBackground(string traceKindId) =>
            traceKindId != null && backgroundKinds.TryGetValue(traceKindId, out bool background) && background;

        internal FootfallDefinition Footfall(string contact, string surface, string gait, string stance)
        {
            foreach (var row in footfalls)
                if (row.Matches(contact, surface, gait, stance)) return row;
            return null;
        }

        internal AmbienceDefinition Ambience(string biome, string weather, float hour)
        {
            foreach (var row in ambience)
                if (row.Matches(biome, weather, hour)) return row;
            return null;
        }

        internal AcousticProfile Profile(string id) => profiles[id];

        private AcousticProfile RequireMode(string profileId, bool sustained)
        {
            if (!profiles.TryGetValue(profileId, out var profile) || profile.Sustained != sustained)
                throw new ArgumentException($"Missing or incompatible acoustic profile '{profileId}'.");
            return profile;
        }
    }
}
