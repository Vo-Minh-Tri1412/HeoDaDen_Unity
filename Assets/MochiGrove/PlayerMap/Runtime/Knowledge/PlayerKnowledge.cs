using System;
using System.Collections.Generic;

namespace MochiGrove.PlayerMap.Runtime.Knowledge
{
    /// <summary>One ledger per attempt and recipient. Incoming entries are already redacted by their producer adapters.</summary>
    public sealed class PlayerKnowledge : IPlayerKnowledgeWriter, IPlayerKnowledgeRead
    {
        public const int TicksPerSecond = 60;

        private readonly Dictionary<string, KnowledgeKindDefinition> kinds = new(StringComparer.Ordinal);
        private readonly List<KnowledgeEntry> entries = new();
        private readonly HashSet<string> entryIds = new(StringComparer.Ordinal);
        private readonly HashSet<string> receiptIds = new(StringComparer.Ordinal);
        private readonly Dictionary<string, (KnowledgeEntry Entry, long? ObservedTick)> latest =
            new(StringComparer.Ordinal);
        private readonly Dictionary<string, long> sightOrigins = new(StringComparer.Ordinal);
        private readonly Dictionary<string, KnowledgeSightSample> lastSight = new(StringComparer.Ordinal);
        private readonly HashSet<(string Source, string Disclosure, string Routine, string Block, string Edition)>
            superseded = new();

        public string AttemptId { get; }
        public string RecipientId { get; }
        public long Revision { get; private set; }

        internal bool TryGetKind(string kindId, out KnowledgeKindDefinition definition) =>
            kinds.TryGetValue(kindId, out definition);

        public PlayerKnowledge(string attemptId, string recipientId, IEnumerable<KnowledgeKindDefinition> definitions)
        {
            if (!HasId(attemptId) || !HasId(recipientId))
                throw new ArgumentException("Map knowledge requires an attempt and a recipient.");

            AttemptId = attemptId;
            RecipientId = recipientId;
            foreach (var definition in definitions)
                kinds.Add(definition.Id, definition);
        }

        /// <summary>Called by Perception, Schedule, player planning and committed interactions after admission.</summary>
        public KnowledgeRecordResult Record(in KnowledgeEntry entry, long commitTick) =>
            entry.Source == KnowledgeSource.DeliveredReport
                ? KnowledgeRecordResult.InvalidInput : RecordAdmitted(entry, commitTick);

        public KnowledgeRecordResult RecordReceipt(in CommittedScoutReceipt receipt, in KnowledgeEntry entry,
            long commitTick)
        {
            if (!receipt.IsScoutPurpose || receipt.AttemptId != AttemptId || receipt.RecipientId != RecipientId ||
                !HasId(receipt.ReportId) || receipt.ReportId != entry.ReceiptId ||
                receipt.ReceivedTick != entry.AcquiredTick || entry.Source != KnowledgeSource.DeliveredReport)
                return KnowledgeRecordResult.InvalidInput;

            return RecordAdmitted(entry, commitTick);
        }

        /// <summary>Updates the remembered sample of an already published sighting without appending a journal entry.</summary>
        public bool RememberSight(string originId, in KnowledgeSightSample sample, long commitTick)
        {
            if (!HasId(originId) || !sightOrigins.TryGetValue(originId, out long originalTick) ||
                sample.Tick < originalTick || sample.Tick > commitTick || !sample.Area.IsValid ||
                !sample.Area.LocalPointMeters.HasValue ||
                (lastSight.TryGetValue(originId, out var previous) && sample.Tick <= previous.Tick))
                return false;

            lastSight[originId] = sample;
            Revision++;
            return true;
        }

        public KnowledgeSnapshot Capture(long checkpointTick)
        {
            if (checkpointTick < 0 || entries.Exists(entry => entry.AcquiredTick > checkpointTick))
                throw new ArgumentOutOfRangeException(nameof(checkpointTick));

            foreach (var sample in lastSight.Values)
                if (sample.Tick > checkpointTick) throw new ArgumentOutOfRangeException(nameof(checkpointTick));

            return new KnowledgeSnapshot(KnowledgeSnapshot.CurrentVersion, AttemptId, RecipientId, checkpointTick,
                entries, lastSight);
        }

        public static bool TryRestore(KnowledgeSnapshot snapshot, string attemptId, string recipientId,
            long checkpointTick, IEnumerable<KnowledgeKindDefinition> definitions, out PlayerKnowledge ledger)
        {
            ledger = null;
            if (snapshot == null || snapshot.Version != KnowledgeSnapshot.CurrentVersion || !HasId(attemptId) ||
                !HasId(recipientId) || snapshot.AttemptId != attemptId || snapshot.RecipientId != recipientId ||
                checkpointTick < 0 || snapshot.CheckpointTick != checkpointTick)
                return false;

            var candidate = new PlayerKnowledge(attemptId, recipientId, definitions);
            foreach (var entry in snapshot.Entries)
                if (candidate.RecordAdmitted(entry, checkpointTick) != KnowledgeRecordResult.Recorded)
                    return false;
            foreach (var sample in snapshot.LastSight)
                if (!candidate.RememberSight(sample.Key, sample.Value, checkpointTick))
                    return false;

            ledger = candidate;
            return true;
        }

        public void Collect(long tick, List<KnowledgeRead> destination)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            destination.Clear();
            latest.Clear();
            superseded.Clear();

            foreach (var entry in entries)
            {
                if (entry.AcquiredTick > tick) continue;
                if (IsPositionEvidence(entry) && HasId(entry.TrackId))
                {
                    var sample = LastSightAt(entry, tick);
                    long? observed = sample?.Tick ?? entry.ObservedTick;
                    if ((sample.HasValue || entry.Area.HasValue) && (!latest.TryGetValue(entry.TrackId, out var current) ||
                        IsNewer(entry, current.Entry, observed, current.ObservedTick)))
                        latest[entry.TrackId] = (entry, observed);
                }
                if (entry.Routine is KnownRoutineWindow window && HasId(window.SupersedesEditionId))
                    superseded.Add(EditionKey(entry, window, window.SupersedesEditionId));
            }

            foreach (var entry in entries)
            {
                if (entry.AcquiredTick > tick) continue;
                bool latestForTrack = !IsPositionEvidence(entry) || !HasId(entry.TrackId) ||
                    (latest.TryGetValue(entry.TrackId, out var current) && current.Entry.EntryId == entry.EntryId);
                bool replaced = entry.Routine is KnownRoutineWindow window &&
                    superseded.Contains(EditionKey(entry, window, window.EditionId));
                destination.Add(Read(entry, tick, latestForTrack, replaced));
            }
        }

        internal static bool IsNewer(in KnowledgeEntry candidate, in KnowledgeEntry current,
            long? candidateObservedTick, long? currentObservedTick)
        {
            int time = Nullable.Compare(candidateObservedTick, currentObservedTick);
            if (time != 0) return time > 0;
            int tier = candidate.EvidenceTier.CompareTo(current.EvidenceTier);
            if (tier != 0) return tier > 0;
            int confidence = candidate.Confidence01.CompareTo(current.Confidence01);
            if (confidence != 0) return confidence > 0;
            return string.CompareOrdinal(candidate.EntryId, current.EntryId) < 0;
        }

        internal static bool IsPositionEvidence(in KnowledgeEntry entry) =>
            entry.Source is KnowledgeSource.Direct or KnowledgeSource.ScoutSensor or
                KnowledgeSource.DeliveredReport or KnowledgeSource.Legacy;

        private KnowledgeSightSample? LastSightAt(in KnowledgeEntry entry, long tick) =>
            entry.Source is KnowledgeSource.Direct or KnowledgeSource.ScoutSensor &&
            HasId(entry.OriginId) && lastSight.TryGetValue(entry.OriginId, out var sample) &&
            sample.Tick <= tick && sample.Tick >= entry.ObservedTick ? sample : null;

        private KnowledgeRead Read(in KnowledgeEntry entry, long tick, bool latestForTrack, bool replaced)
        {
            var sample = LastSightAt(entry, tick);
            var area = sample?.Area ?? entry.Area;
            long? observed = sample?.Tick ?? entry.ObservedTick;
            float radius = area?.RadiusMeters ?? 0;
            if (!kinds.TryGetValue(entry.KindId, out var kind))
                return new KnowledgeRead(entry, KnowledgeAge.History, radius, false, latestForTrack, replaced,
                    area, observed);

            long age = tick - (observed ?? entry.AcquiredTick);
            var grade = age < kind.StaleAtTicks ? KnowledgeAge.Recent : KnowledgeAge.Stale;
            if (kind.IsMobile && IsPositionEvidence(entry) && area.HasValue)
            {
                radius = (float)Math.Min(kind.RadiusCapMeters,
                    radius + kind.DriftMetersPerSecond * (age / (double)TicksPerSecond));
                if (age >= kind.MapUntilTicks || radius >= kind.RadiusCapMeters)
                    grade = KnowledgeAge.History;
            }

            bool hasHeading = grade == KnowledgeAge.Recent && area?.HeadingDegrees != null &&
                (entry.Source == KnowledgeSource.Planned || (IsPositionEvidence(entry) && observed.HasValue));
            return new KnowledgeRead(entry, grade, radius, hasHeading, latestForTrack, replaced, area, observed);
        }

        private KnowledgeRecordResult RecordAdmitted(in KnowledgeEntry entry, long commitTick)
        {
            if (!IsValid(entry, commitTick)) return KnowledgeRecordResult.InvalidInput;
            if (entryIds.Contains(entry.EntryId) || (HasId(entry.ReceiptId) && receiptIds.Contains(entry.ReceiptId)))
                return KnowledgeRecordResult.AlreadyRecorded;

            entries.Add(entry);
            entryIds.Add(entry.EntryId);
            if (HasId(entry.ReceiptId)) receiptIds.Add(entry.ReceiptId);
            if (entry.Source is KnowledgeSource.Direct or KnowledgeSource.ScoutSensor)
                sightOrigins.TryAdd(entry.OriginId, entry.ObservedTick.Value);
            Revision++;
            return KnowledgeRecordResult.Recorded;
        }

        private static bool IsValid(in KnowledgeEntry entry, long commitTick)
        {
            if (!HasId(entry.EntryId) || !HasId(entry.KindId) || !Enum.IsDefined(typeof(KnowledgeSource), entry.Source) ||
                entry.AcquiredTick < 0 || entry.AcquiredTick > commitTick || entry.ObservedTick < 0 ||
                entry.ObservedTick > entry.AcquiredTick || !float.IsFinite(entry.Confidence01) ||
                entry.Confidence01 < 0 || entry.Confidence01 > 1 || entry.Area?.IsValid == false ||
                (entry.Source == KnowledgeSource.DeliveredReport) != HasId(entry.ReceiptId))
                return false;

            if ((entry.Source is KnowledgeSource.Direct or KnowledgeSource.ScoutSensor or KnowledgeSource.DeliveredReport) &&
                (!entry.ObservedTick.HasValue || !HasId(entry.OriginId)))
                return false;

            if (entry.Routine.HasValue && (!(entry.Source is KnowledgeSource.LearnedRoutine or KnowledgeSource.Planned) ||
                !entry.Routine.Value.IsValid || !HasId(entry.SourceId)))
                return false;

            var details = entry.Details;
            return (details.Route == null || (entry.Area.HasValue &&
                    (entry.Source == KnowledgeSource.Planned ||
                        (entry.Routine.HasValue && HasId(entry.Routine.Value.RouteDisclosureId))))) &&
                (!details.FanDegrees.HasValue ||
                    (float.IsFinite(details.FanDegrees.Value) && details.FanDegrees > 0 && details.FanDegrees <= 360 &&
                        details.RangeMeters.HasValue && entry.Area?.HeadingDegrees != null)) &&
                (!details.RangeMeters.HasValue || (float.IsFinite(details.RangeMeters.Value) && details.RangeMeters > 0)) &&
                (!details.EstimatedArrivalTick.HasValue ||
                    (entry.ObservedTick.HasValue && details.EstimatedArrivalTick >= entry.ObservedTick));
        }

        private static (string, string, string, string, string) EditionKey(in KnowledgeEntry entry,
            in KnownRoutineWindow window, string edition) =>
            (entry.SourceId, window.DisclosureId, window.RoutineId, window.BlockId, edition);

        private static bool HasId(string value) => !string.IsNullOrWhiteSpace(value);
    }
}
