using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MochiGrove.PlayerFoundation.Runtime.Unlocks
{
    public sealed class StoryUnlocks
    {
        private readonly string profileId;
        private readonly Dictionary<string, (string[] Elements, string[] Abilities)> grants = new(StringComparer.Ordinal);
        private readonly HashSet<string> elements = new(StringComparer.Ordinal);
        private readonly HashSet<string> abilities = new(StringComparer.Ordinal);

        public StoryUnlocks(StoryUnlockProfile profile, IEnumerable<string> paletteElementIds,
            IEnumerable<string> supportedAbilityIds, StoryUnlockSaveSection saved = null)
        {
            if (profile == null)
                throw new ArgumentNullException(nameof(profile));
            if (string.IsNullOrWhiteSpace(profile.Id) || profile.Grants == null)
                throw new ArgumentException("Invalid story unlock profile.", nameof(profile));
            profileId = profile.Id;

            var catalogElements = ReadCatalog(paletteElementIds, nameof(paletteElementIds));
            var catalogAbilities = ReadCatalog(supportedAbilityIds, nameof(supportedAbilityIds));
            var initial = ReadSet(profile.Initial, catalogElements, catalogAbilities);
            foreach (var grant in profile.Grants)
            {
                if (grant == null || string.IsNullOrWhiteSpace(grant.EventId))
                    throw new ArgumentException("A story unlock grant requires an event ID.", nameof(profile));
                var set = ReadSet(grant.Unlocks, catalogElements, catalogAbilities);
                if (set.Elements.Length + set.Abilities.Length == 0 || !grants.TryAdd(grant.EventId, set))
                    throw new ArgumentException("Empty or duplicate story unlock grant: " + grant.EventId, nameof(profile));
            }

            if (saved != null)
            {
                if (saved.schemaVersion != StoryUnlockSaveSection.Version || saved.profileId != profileId ||
                    !TryReadIds(saved.elementIds, catalogElements, out var savedElements) ||
                    !TryReadIds(saved.abilityIds, catalogAbilities, out var savedAbilities))
                    throw new InvalidDataException("Invalid saved story unlocks for this profile.");
                elements.UnionWith(savedElements);
                abilities.UnionWith(savedAbilities);
            }
            else
            {
                elements.UnionWith(initial.Elements);
                abilities.UnionWith(initial.Abilities);
            }

            if (profile.GrantEntireCatalog)
            {
                elements.UnionWith(catalogElements);
                abilities.UnionWith(catalogAbilities);
            }
        }

        public bool HasElement(string id) => id != null && elements.Contains(id);
        public bool HasAbility(string id) => id != null && abilities.Contains(id);

        /// <summary>Apply an already committed story or quest event. Returns true when the set of rights changes.</summary>
        public bool TryGrant(string eventId)
        {
            if (eventId == null || !grants.TryGetValue(eventId, out var grant))
                return false;

            int before = elements.Count + abilities.Count;
            elements.UnionWith(grant.Elements);
            abilities.UnionWith(grant.Abilities);
            return before != elements.Count + abilities.Count;
        }

        public StoryUnlockSaveSection Capture() => new StoryUnlockSaveSection
        {
            schemaVersion = StoryUnlockSaveSection.Version,
            profileId = profileId,
            elementIds = elements.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
            abilityIds = abilities.OrderBy(id => id, StringComparer.Ordinal).ToArray()
        };

        private static HashSet<string> ReadCatalog(IEnumerable<string> source, string parameter)
        {
            if (!TryReadIds(source, null, out var ids))
                throw new ArgumentException("Invalid or duplicate ID in the unlock catalogue.", parameter);
            return ids;
        }

        private static (string[] Elements, string[] Abilities) ReadSet(StoryUnlockSet set, HashSet<string> catalogElements,
            HashSet<string> catalogAbilities)
        {
            if (set == null || !TryReadIds(set.ElementIds, catalogElements, out var elementIds) ||
                !TryReadIds(set.AbilityIds, catalogAbilities, out var abilityIds))
                throw new ArgumentException("An unlock set contains missing, duplicate or unknown IDs.");
            return (elementIds.ToArray(), abilityIds.ToArray());
        }

        private static bool TryReadIds(IEnumerable<string> source, HashSet<string> catalog, out HashSet<string> ids)
        {
            ids = new HashSet<string>(StringComparer.Ordinal);
            if (source == null)
                return false;
            foreach (string id in source)
                if (string.IsNullOrWhiteSpace(id) || (catalog != null && !catalog.Contains(id)) || !ids.Add(id))
                    return false;
            return true;
        }
    }
}
