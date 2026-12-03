namespace MochiGrove.PlayerMap.Runtime
{
    public readonly struct KnowledgeRead
    {
        public readonly KnowledgeEntry Entry;
        public readonly KnowledgeAge Age;
        public readonly float RadiusMeters;
        public readonly KnownArea? LatestKnownArea;
        public readonly long? LatestObservedTick;
        public readonly bool ShowHeading, IsLatestForTrack, IsSuperseded;

        public KnowledgeRead(in KnowledgeEntry entry, KnowledgeAge age, float radiusMeters,
            bool showHeading, bool isLatestForTrack, bool isSuperseded)
            : this(entry, age, radiusMeters, showHeading, isLatestForTrack, isSuperseded,
                entry.Area, entry.ObservedTick) { }

        internal KnowledgeRead(in KnowledgeEntry entry, KnowledgeAge age, float radiusMeters,
            bool showHeading, bool isLatestForTrack, bool isSuperseded, KnownArea? latestKnownArea,
            long? latestObservedTick) =>
            (Entry, Age, RadiusMeters, ShowHeading, IsLatestForTrack, IsSuperseded, LatestKnownArea, LatestObservedTick) =
            (entry, age, radiusMeters, showHeading, isLatestForTrack, isSuperseded, latestKnownArea, latestObservedTick);

        public long AgeTicks(long tick) => tick - (LatestObservedTick ?? Entry.AcquiredTick);
    }
}
