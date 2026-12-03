namespace MochiGrove.PlayerMap.Runtime
{
    public readonly struct KnowledgeEntry
    {
        public readonly string EntryId, KindId, TrackId, SourceId, OriginId, ReceiptId, DetailKey;
        public readonly KnowledgeSource Source;
        public readonly long? ObservedTick;
        public readonly long AcquiredTick;
        public readonly float Confidence01;
        public readonly byte EvidenceTier;
        public readonly KnownArea? Area;
        public readonly KnownRoutineWindow? Routine;
        public readonly KnowledgeDetails Details;

        public KnowledgeEntry(string entryId, string kindId, string trackId, string sourceId,
            string originId, string receiptId, string detailKey, KnowledgeSource source, long? observedTick,
            long acquiredTick, float confidence01, byte evidenceTier, KnownArea? area, KnownRoutineWindow? routine)
            : this(entryId, kindId, trackId, sourceId, originId, receiptId, detailKey, source, observedTick,
                acquiredTick, confidence01, evidenceTier, area, routine, default) { }

        public KnowledgeEntry(string entryId, string kindId, string trackId, string sourceId,
            string originId, string receiptId, string detailKey, KnowledgeSource source, long? observedTick,
            long acquiredTick, float confidence01, byte evidenceTier, KnownArea? area, KnownRoutineWindow? routine,
            KnowledgeDetails details) =>
            (EntryId, KindId, TrackId, SourceId, OriginId, ReceiptId, DetailKey, Source, ObservedTick,
                AcquiredTick, Confidence01, EvidenceTier, Area, Routine, Details) = (entryId, kindId, trackId,
                sourceId, originId, receiptId, detailKey, source, observedTick,
                acquiredTick, confidence01, evidenceTier, area, routine, details);
    }
}
