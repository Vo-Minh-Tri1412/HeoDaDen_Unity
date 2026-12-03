using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    public sealed partial class AgentPerception
    {
        public PerceptionSnapshot CaptureSnapshot()
        {
            if (publishing || pending.Count != 0)
                throw new InvalidOperationException("Publish observations before checkpointing Perception.");
            var rows = tracks.Select(entry =>
            {
                var track = entry.Value;
                return new PerceptionTrackSnapshot(entry.Key.Observer, entry.Key.Subject, track.Observer, track.Id,
                    track.Tick, track.SampleTick, track.ExpiresTick, track.LostTick, track.DwellTicks, track.Detection,
                    track.Measurement.Quality, track.LastUncertaintyMeters, track.LastSeen, track.Attentive,
                    track.PublishedSight, track.PublishedIdentity);
            }).OrderBy(row => row.TrackId, StringComparer.Ordinal).ToArray();
            var counterRows = counters.OrderBy(entry => SubjectOrder(entry.Key), StringComparer.Ordinal)
                .Select(entry => (entry.Key, entry.Value)).ToArray();
            var traceRows = sensed.OrderBy(entry => entry.Value.First.ObservationId, StringComparer.Ordinal)
                .Select(entry => (entry.Key.Observer, entry.Key.TraceId, entry.Value.First, entry.Value.Latest)).ToArray();
            return new PerceptionSnapshot(PerceptionSnapshot.CurrentVersion, currentTick, rows, counterRows, traceRows);
        }

        public bool TryRestore(PerceptionSnapshot snapshot)
        {
            if (snapshot == null || snapshot.Version != PerceptionSnapshot.CurrentVersion ||
                snapshot.Tick < 0 || currentTick != 0 || counters.Count != 0 || pending.Count != 0)
                return false;

            var restoredCounters = new Dictionary<SubjectRef, long>();
            foreach (var (observer, counter) in snapshot.Counters)
                if (!ValidSubject(observer) || !observerIds(observer).IsValid || counter <= 0 ||
                    !restoredCounters.TryAdd(observer, counter))
                    return false;

            var restoredTracks = new Dictionary<(SubjectRef, SubjectRef), SightTrack>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in snapshot.Tracks)
                if (!restoredCounters.ContainsKey(row.Observer) || !ValidSubject(row.Subject) ||
                    row.Observer.Equals(row.Subject) || !row.ObserverId.IsValid ||
                    !row.ObserverId.Equals(observerIds(row.Observer)) || !AppraisalReadings.IsId(row.TrackId) ||
                    !ids.Add(row.TrackId) || row.Tick != snapshot.Tick || row.SampleTick < 0 ||
                    row.SampleTick > row.Tick || row.ExpiresTick < row.SampleTick ||
                    row.LostTick < -1 || row.LostTick > row.Tick || row.DwellTicks < 0 ||
                    !double.IsFinite(row.Detection) || row.Detection < 0 || row.Detection > 1 ||
                    !AppraisalReadings.Is01(row.Quality) || !float.IsFinite(row.UncertaintyMeters) ||
                    row.UncertaintyMeters < 0 || row.LastSeen.HasValue && !AppraisalReadings.IsWorldPoint(row.LastSeen.Value) ||
                    !restoredTracks.TryAdd((row.Observer, row.Subject), new SightTrack(row)))
                    return false;

            var restoredTraces = new Dictionary<(SubjectRef Observer, string TraceId), (AgentEvidence, TraceEstimate)>();
            foreach (var (observer, traceId, first, latest) in snapshot.Traces)
            {
                if (!restoredCounters.ContainsKey(observer) || !AppraisalReadings.IsId(traceId) ||
                    !ValidClue(first, observerIds(observer), snapshot.Tick) ||
                    first.ObservationId != latest.ObservationId || !AppraisalReadings.IsWorldPoint(latest.Location) ||
                    !AppraisalReadings.Is01(latest.Confidence01) || !AppraisalReadings.HasUsableChannels(latest.Channel) ||
                    !float.IsFinite(latest.UncertaintyMeters) || latest.UncertaintyMeters < 0 ||
                    first.ObservedTick > latest.SampleTick || latest.SampleTick > snapshot.Tick ||
                    latest.ExpiresTick <= latest.SampleTick ||
                    !ids.Add(first.ObservationId) || !restoredTraces.TryAdd((observer, traceId), (first, latest)))
                    return false;
            }

            tracks = restoredTracks;
            sensed = restoredTraces;
            counters = restoredCounters;
            currentTick = snapshot.Tick;
            return true;
        }

        private static bool ValidClue(in AgentEvidence evidence, AgentId observer, long tick) =>
            evidence.Observer.Equals(observer) && evidence.Kind == AgentEvidenceKind.IndirectClue &&
            !evidence.RecognizedSubject.IsValid && AppraisalReadings.IsId(evidence.ObservationId) &&
            AppraisalReadings.IsId(evidence.EvidenceTypeId) && AppraisalReadings.IsWorldPoint(evidence.Location) &&
            AppraisalReadings.HasUsableChannels(evidence.Channel) && AppraisalReadings.Is01(evidence.Confidence01) &&
            float.IsFinite(evidence.UncertaintyMeters) && evidence.UncertaintyMeters >= 0 &&
            evidence.ObservedTick >= 0 && evidence.ObservedTick <= tick && evidence.ExpiresTick > evidence.ObservedTick;

        private static string SubjectOrder(in SubjectRef subject) =>
            FormattableString.Invariant($"{subject.Kind}/{Uri.EscapeDataString(subject.InstanceId)}/{subject.Generation}");
    }
}
