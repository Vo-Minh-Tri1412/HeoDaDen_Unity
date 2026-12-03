using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.PlayerMap.Runtime.Knowledge
{
    /// <summary>Projection in known region coordinates. The view adapter owns layout and WorldToUv.</summary>
    public sealed class PlayerKnowledgeMap
    {
        private readonly PlayerKnowledge knowledge;
        private readonly Func<string, string> text;
        private readonly List<KnowledgeRead> rows = new();
        private readonly Dictionary<string, KnowledgeRead> latestByOrigin = new(StringComparer.Ordinal);
        private readonly Dictionary<string, KnowledgeRead> visibleByTrack = new(StringComparer.Ordinal);
        private readonly HashSet<string> knownSpecies = new(StringComparer.Ordinal);

        public PlayerKnowledgeMap(PlayerKnowledge knowledge, Func<string, string> resolveGameString)
        {
            this.knowledge = knowledge ?? throw new ArgumentNullException(nameof(knowledge));
            text = resolveGameString ?? throw new ArgumentNullException(nameof(resolveGameString));
        }

        public string NameKey(in KnowledgeEntry entry) => entry.Details.NameKey ??
            (knowledge.TryGetKind(entry.KindId, out var kind) ? kind.NameKey : entry.DetailKey);

        public void CollectJournal(long tick, List<KnowledgeRead> destination)
        {
            knowledge.Collect(tick, destination);
            destination.Sort(static (a, b) =>
            {
                int time = b.Entry.AcquiredTick.CompareTo(a.Entry.AcquiredTick);
                return time != 0 ? time : string.CompareOrdinal(a.Entry.EntryId, b.Entry.EntryId);
            });
        }

        /// <param name="currentSight">Synchronous C04 sight positions at tick, keyed by redacted OriginId.</param>
        public void CollectWorldMap(long tick, KnowledgeMapFilter filter, double? previewMinute,
            IReadOnlyDictionary<string, KnowledgeSightSample> currentSight, List<KnowledgeMapMarker> destination)
        {
            if (previewMinute.HasValue &&
                (!double.IsFinite(previewMinute.Value) || previewMinute < 0 || previewMinute >= 1440))
                throw new ArgumentOutOfRangeException(nameof(previewMinute));

            knowledge.Collect(tick, rows);
            BuildIndexes(tick, currentSight);
            destination.Clear();
            string query = filter.Search?.Trim();
            foreach (var row in rows)
            {
                if (TryProject(row, tick, filter, query, previewMinute, currentSight, out var marker))
                    destination.Add(marker);
            }
        }

        public void CollectMinimap(long tick, KnowledgeMapFilter filter, string regionId, Vector3 localPosition,
            float rangeMeters, IReadOnlyDictionary<string, KnowledgeSightSample> currentSight,
            List<KnowledgeMapMarker> destination)
        {
            if (!float.IsFinite(rangeMeters) || rangeMeters < 0)
                throw new ArgumentOutOfRangeException(nameof(rangeMeters));

            CollectWorldMap(tick, filter, null, currentSight, destination);
            for (int i = destination.Count - 1; i >= 0; i--)
            {
                var marker = destination[i];
                if (marker.Age != KnowledgeAge.Recent || marker.Area.RegionId != regionId ||
                    marker.Source is KnowledgeSource.Rumour or KnowledgeSource.LearnedRoutine or KnowledgeSource.Planned ||
                    marker.Area.LocalPointMeters is not Vector3 point ||
                    PlayerMapDefinition.DistanceMeters(point, new Vector2(localPosition.x, localPosition.z)) > rangeMeters)
                    destination.RemoveAt(i);
            }
        }

        private void BuildIndexes(long tick, IReadOnlyDictionary<string, KnowledgeSightSample> currentSight)
        {
            knownSpecies.Clear();
            latestByOrigin.Clear();
            visibleByTrack.Clear();
            foreach (var row in rows)
            {
                var entry = row.Entry;
                if (!string.IsNullOrWhiteSpace(entry.Details.RevealsSpeciesId))
                    knownSpecies.Add(entry.Details.RevealsSpeciesId);

                if (HasTrack(entry) && TryReadCurrentSight(entry, tick, currentSight, out _) &&
                    (!visibleByTrack.TryGetValue(entry.TrackId, out var visible) ||
                        IsNewer(row, visible)))
                    visibleByTrack[entry.TrackId] = row;
            }

            foreach (var row in rows)
            {
                var entry = row.Entry;
                if (!IsLatestMarker(row) || !row.LatestKnownArea.HasValue || !PlayerKnowledge.IsPositionEvidence(entry) ||
                    string.IsNullOrWhiteSpace(entry.OriginId))
                    continue;
                if (!latestByOrigin.TryGetValue(entry.OriginId, out var current) ||
                    PreferOrigin(row, current, tick, currentSight))
                    latestByOrigin[entry.OriginId] = row;
            }
        }

        private bool IsLatestMarker(in KnowledgeRead row) =>
            (HasTrack(row.Entry) && visibleByTrack.TryGetValue(row.Entry.TrackId, out var visible))
                ? visible.Entry.EntryId == row.Entry.EntryId : row.IsLatestForTrack;

        private static bool HasTrack(in KnowledgeEntry entry) =>
            PlayerKnowledge.IsPositionEvidence(entry) && !string.IsNullOrWhiteSpace(entry.TrackId);

        private static bool IsNewer(in KnowledgeRead row, in KnowledgeRead current) =>
            PlayerKnowledge.IsNewer(row.Entry, current.Entry, row.LatestObservedTick, current.LatestObservedTick);

        private static bool PreferOrigin(in KnowledgeRead row, in KnowledgeRead current, long tick,
            IReadOnlyDictionary<string, KnowledgeSightSample> currentSight)
        {
            bool live = TryReadCurrentSight(row.Entry, tick, currentSight, out _);
            bool currentLive = TryReadCurrentSight(current.Entry, tick, currentSight, out _);
            return live != currentLive ? live : IsNewer(row, current);
        }

        private static bool TryReadCurrentSight(in KnowledgeEntry entry, long tick,
            IReadOnlyDictionary<string, KnowledgeSightSample> currentSight, out KnownArea area)
        {
            area = default;
            if (entry.Source is not (KnowledgeSource.Direct or KnowledgeSource.ScoutSensor) ||
                currentSight == null || string.IsNullOrWhiteSpace(entry.OriginId) ||
                !currentSight.TryGetValue(entry.OriginId, out var sample) || sample.Tick != tick ||
                !sample.Area.IsValid || !sample.Area.LocalPointMeters.HasValue)
                return false;

            area = sample.Area;
            return true;
        }

        private bool TryProject(in KnowledgeRead row, long tick, KnowledgeMapFilter filter, string query,
            double? previewMinute, IReadOnlyDictionary<string, KnowledgeSightSample> currentSight,
            out KnowledgeMapMarker marker)
        {
            marker = default;
            var entry = row.Entry;
            if (!IsLatestMarker(row) || row.IsSuperseded || row.LatestKnownArea is not KnownArea area ||
                !knowledge.TryGetKind(entry.KindId, out var kind) ||
                (kind.RequiredSpeciesId != null && !knownSpecies.Contains(kind.RequiredSpeciesId)) ||
                !filter.Includes(kind.Affiliation, entry.Source) || (kind.Icon == MapIcon.Trace && !filter.ShowTraces))
                return false;

            if (PlayerKnowledge.IsPositionEvidence(entry) && !string.IsNullOrWhiteSpace(entry.OriginId) &&
                latestByOrigin.TryGetValue(entry.OriginId, out var origin) && origin.Entry.EntryId != entry.EntryId)
                return false;
            if (previewMinute.HasValue && entry.Routine is KnownRoutineWindow window &&
                !window.ContainsMinute(previewMinute.Value))
                return false;

            string name = NameKey(entry);
            if (!string.IsNullOrEmpty(query) && !Matches(name, query) && !Matches(entry.Details.GroupKey, query))
                return false;

            bool live = TryReadCurrentSight(entry, tick, currentSight, out var sight);

            if (row.Age == KnowledgeAge.History && !live) return false;

            var style = entry.Source is KnowledgeSource.LearnedRoutine or KnowledgeSource.Planned ? MapLineStyle.Dashed :
                live ? MapLineStyle.Solid : MapLineStyle.Dotted;
            bool rumour = entry.Source == KnowledgeSource.Rumour;
            if (live)
                area = sight;
            else
                area = new KnownArea(area.RegionId, rumour ? null : area.LocalPointMeters, row.RadiusMeters,
                    row.ShowHeading ? area.HeadingDegrees : null);

            long ageTicks = live ? 0 : row.AgeTicks(tick);
            float freshness = 1 - (float)Math.Min(1, ageTicks / (double)kind.MapUntilTicks);
            bool uncertain = entry.Details.Uncertain || rumour || (style == MapLineStyle.Dotted) ||
                (live && area.RadiusMeters > 0);
            bool showFan = area.HeadingDegrees.HasValue && !rumour;
            long? arrivalTick = area.HeadingDegrees.HasValue && entry.Details.EstimatedArrivalTick > tick
                ? entry.Details.EstimatedArrivalTick - tick : null;

            marker = new KnowledgeMapMarker(entry.EntryId, name, entry.Details.GroupKey, kind.IconId,
                kind.Affiliation, rumour ? MapIcon.Area : kind.Icon, style, entry.Source, area,
                entry.Routine, entry.Details.Route, live ? KnowledgeAge.Recent : row.Age, uncertain, freshness,
                showFan ? entry.Details.FanDegrees : null, showFan ? entry.Details.RangeMeters : null,
                ageTicks, arrivalTick);
            return true;
        }

        private bool Matches(string key, string query) => !string.IsNullOrEmpty(key) &&
            text(key)?.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
