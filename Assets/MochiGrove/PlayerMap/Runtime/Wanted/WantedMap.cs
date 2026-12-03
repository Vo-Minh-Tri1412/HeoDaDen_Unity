using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.PlayerMap.Runtime.Wanted
{
    /// <summary>Map layer and common map-hover/HUD query for the subject bound by the host.</summary>
    public sealed class WantedMap<TKnowledge>
    {
        private readonly Dictionary<string, List<PostZone>> byRegion = new(StringComparer.Ordinal);
        private readonly Func<string, TKnowledge> readPost;

        public WantedMap(IEnumerable<PostZone> zones, Func<string, TKnowledge> readPost)
        {
            if (zones == null)
                throw new ArgumentNullException(nameof(zones));
            this.readPost = readPost ?? throw new ArgumentNullException(nameof(readPost));

            var keys = new HashSet<(string RegionId, string PostId)>();
            foreach (var zone in zones)
            {
                if (zone == null || !zone.IsValid() || !keys.Add((zone.RegionId, zone.PostId)))
                    throw new ArgumentException("Invalid or duplicate post zone in region.", nameof(zones));

                if (!byRegion.TryGetValue(zone.RegionId, out var region))
                {
                    region = new List<PostZone>();
                    byRegion.Add(zone.RegionId, region);
                }
                region.Add(zone);
            }

            foreach (var region in byRegion.Values)
                region.Sort(CompareZones);
        }

        /// <summary>Writes the region's zone outlines in paint order, highest priority last.</summary>
        public void CollectOverlays(string regionId, List<PostZone> destination)
        {
            if (destination == null)
                throw new ArgumentNullException(nameof(destination));
            destination.Clear();
            if (regionId == null || !byRegion.TryGetValue(regionId, out var region))
                return;

            for (int i = region.Count - 1; i >= 0; i--)
                destination.Add(region[i]);
        }

        public bool TryReadAt(string regionId, Vector2 position, out WantedZoneRead<TKnowledge> read)
        {
            if (regionId != null && byRegion.TryGetValue(regionId, out var region))
            {
                foreach (var zone in region)
                {
                    if (!zone.Contains(position))
                        continue;

                    read = new WantedZoneRead<TKnowledge>(zone, readPost(zone.PostId));
                    return true;
                }
            }
            read = default;
            return false;
        }

        private static int CompareZones(PostZone first, PostZone second)
        {
            int priority = second.Priority.CompareTo(first.Priority);
            return priority != 0 ? priority : string.CompareOrdinal(first.PostId, second.PostId);
        }
    }
}
