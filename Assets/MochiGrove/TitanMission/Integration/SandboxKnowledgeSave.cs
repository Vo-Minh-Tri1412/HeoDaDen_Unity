using System;
using System.Linq;
using MochiGrove.PlayerMap.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class SandboxKnowledgeSave
    {
        public string id, kind, track, sourceId, origin, receipt, detail, region;
        public KnowledgeSource source;
        public long observed, acquired, lastObserved = -1;
        public Vector3 position, lastPosition;
        public float heading, lastHeading;
        public bool hasHeading, lastHasHeading;
        public string nameKey, disclosure, edition, routine, block;
        public int startMinute, endMinute;
        public Vector3[] route;

        internal SandboxKnowledgeSave(in KnowledgeEntry entry, KnowledgeSightSample? last)
        {
            id = entry.EntryId;
            kind = entry.KindId;
            track = entry.TrackId;
            sourceId = entry.SourceId;
            origin = entry.OriginId;
            receipt = entry.ReceiptId;
            detail = entry.DetailKey;
            source = entry.Source;
            observed = entry.ObservedTick ?? -1;
            nameKey = entry.Details.NameKey;
            if (entry.Routine is KnownRoutineWindow window)
            {
                disclosure = window.DisclosureId;
                edition = window.EditionId;
                routine = window.RoutineId;
                block = window.BlockId;
                startMinute = window.StartMinute;
                endMinute = window.EndMinute;
                route = entry.Details.Route.Points.ToArray();
            }
            acquired = entry.AcquiredTick;
            var area = entry.Area.Value;
            region = area.RegionId;
            position = area.LocalPointMeters.Value;
            hasHeading = area.HeadingDegrees.HasValue;
            heading = area.HeadingDegrees.GetValueOrDefault();
            if (last is not KnowledgeSightSample sample) return;
            lastObserved = sample.Tick;
            lastPosition = sample.Area.LocalPointMeters.Value;
            lastHasHeading = sample.Area.HeadingDegrees.HasValue;
            lastHeading = sample.Area.HeadingDegrees.GetValueOrDefault();
        }

        internal KnowledgeEntry Entry() => new(id, kind, track, sourceId, origin, receipt, detail, source,
            observed >= 0 ? observed : null, acquired, 1, 1, new KnownArea(region, position, 0, hasHeading ? heading : null),
            disclosure == null || disclosure.Length == 0 ? null :
                new KnownRoutineWindow(disclosure, edition, null, routine, block, disclosure, startMinute, endMinute),
            new KnowledgeDetails(nameKey: string.IsNullOrEmpty(nameKey) ? null : nameKey,
                route: route == null || route.Length == 0 ? null : new KnownRouteSegment(route)));

        internal KnowledgeSightSample LastSight() => new(lastObserved,
            new KnownArea(region, lastPosition, 0, lastHasHeading ? lastHeading : null));
    }
}
