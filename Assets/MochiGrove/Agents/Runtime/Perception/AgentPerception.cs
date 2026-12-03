using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    public sealed partial class AgentPerception : IAgentPerception
    {
        private readonly IPerceptionWorld world;
        private readonly Func<SubjectRef, AgentId> observerIds;
        private readonly Func<SubjectRef, PerceptionProfile> profiles;
        private readonly Func<SubjectRef, SubjectRef, AgentDetail> detailFor;
        private readonly Func<SubjectRef, SubjectRef, SightEvidenceProfile> evidenceFor;
        private readonly Func<SubjectRef, long, bool> sightMask;
        private Dictionary<(SubjectRef Observer, SubjectRef Subject), SightTrack> tracks = new();
        private Dictionary<SubjectRef, long> counters = new();
        private readonly List<(SubjectRef Observer, SubjectRef Subject)> retired = new();
        private readonly List<SightPoint> points = new();
        private readonly List<PerceivedSignal> candidateSignals = new();
        private readonly List<string> candidateTags = new();
        private List<AgentEvidence> pending = new();
        private List<AgentEvidence> publication = new();
        private long currentTick;
        private bool publishing;

        public AgentPerception(IPerceptionWorld world, Func<SubjectRef, AgentId> observerIds,
            Func<SubjectRef, PerceptionProfile> profiles, Func<SubjectRef, SubjectRef, AgentDetail> detailFor,
            Func<SubjectRef, SubjectRef, SightEvidenceProfile> evidenceFor, Func<SubjectRef, long, bool> sightMask = null)
        {
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            this.observerIds = observerIds ?? throw new ArgumentNullException(nameof(observerIds));
            this.profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
            this.detailFor = detailFor ?? throw new ArgumentNullException(nameof(detailFor));
            this.evidenceFor = evidenceFor ?? throw new ArgumentNullException(nameof(evidenceFor));
            this.sightMask = sightMask;
        }

        public event Action<AgentEvidence> Observed;
        public event Action<AgentId, string, long> SightEnded;

        public void Advance(long tick)
        {
            if (tick <= currentTick) return;
            currentTick = tick;
            retired.Clear();
            foreach (var (pair, state) in tracks)
            {
                var profile = profiles(pair.Observer);
                state.Advance(tick, profile, pending);
                if (state.ExpiresTick <= tick)
                    state.ClearProjection();
                if (state.CanRetire(tick, profile)) retired.Add(pair);
            }
            foreach (var pair in retired) tracks.Remove(pair);
        }

        // Called at the perception publication phase, including facts from precommit scans.
        public void PublishObservations()
        {
            if (publishing) return;
            publishing = true;
            (publication, pending) = (pending, publication);
            publication.Sort(CompareFacts);
            int sent = 0;
            try
            {
                while (sent < publication.Count)
                {
                    var fact = publication[sent++];
                    Observed?.Invoke(fact);
                }
            }
            finally
            {
                for (int i = sent; i < publication.Count; i++) pending.Add(publication[i]);
                publication.Clear();
                publishing = false;
            }
        }

        public void InvalidateSight(in SubjectRef subject, long tick) => Invalidate(subject, tick, true);

        public void OnSightMaskChanged(SubjectRef subject, long tick) => Invalidate(subject, tick, false);

        private void Invalidate(in SubjectRef subject, long tick, bool affectsObserver)
        {
            if (tick < currentTick || !ValidSubject(subject)) return;
            Advance(tick);
            foreach (var (pair, track) in tracks)
            {
                if (pair.Subject.Equals(subject) || affectsObserver && pair.Observer.Equals(subject))
                {
                    track.Invalidate(tick, pending);
                    SightEnded?.Invoke(track.Observer, track.Id, tick);
                }
            }
        }

        public void Scan(in SubjectRef observer, in SubjectRef subject, long tick, long expiresTick)
        {
            if (tick < currentTick || expiresTick <= tick || !ValidSubject(observer) ||
                !ValidSubject(subject) || observer.Equals(subject))
                return;
            Advance(tick);
            var pair = (observer, subject);
            tracks.TryGetValue(pair, out var track);
            var detail = detailFor(observer, subject);
            if (detail == AgentDetail.Unloaded)
            {
                if (track != null && track.ExpiresTick > tick)
                {
                    track.Invalidate(tick, pending);
                    SightEnded?.Invoke(track.Observer, track.Id, tick);
                }
                return;
            }
            if (track != null && track.SampleTick == tick && track.ExpiresTick > tick && track.Detail == detail)
                return;

            var profile = profiles(observer);
            var observerId = observerIds(observer);
            if (!observerId.IsValid) return;
            if (detail == AgentDetail.Near)
                expiresTick = Math.Min(expiresTick, tick + Math.Min(profile.MaxNearLeaseTicks, long.MaxValue - tick));

            points.Clear();
            candidateSignals.Clear();
            candidateTags.Clear();
            var readiness = world.Sample(observer, subject, tick, points, candidateSignals, candidateTags,
                out var point, out float motionGain, out bool sightSuppressed);
            var reading = SightRules.Measure(profile, points, readiness, motionGain,
                sightSuppressed || sightMask?.Invoke(subject, tick) == true);
            if (reading.Status == SightStatus.Visible && !AppraisalReadings.IsWorldPoint(point))
                reading = default;
            var evidence = reading.Status == SightStatus.Visible ? evidenceFor(observer, subject) : default;
            if (track == null)
            {
                track = new SightTrack(NextId(observer, observerId), observerId, tick);
                tracks.Add(pair, track);
            }
            track.Apply(tick, expiresTick, reading, detail, point, evidence, profile);
            // The adapter supplies only candidates from exposed parts. Gate high-detail qualifiers again here.
            track.Signals = reading.PrimaryQuality >= profile.DetailThreshold && reading.PrimaryQuality > 0
                ? CopySightSignals(candidateSignals) : Array.Empty<PerceivedSignal>();
            track.Tags = reading.PrimaryQuality >= profile.DetailThreshold && reading.PrimaryQuality > 0
                ? AppraisalReadings.Copy(candidateTags) : Array.Empty<string>();

            if (reading.Status == SightStatus.Visible) track.ObserveThrough(tick, profile, pending);
            else SightEnded?.Invoke(track.Observer, track.Id, tick);
        }

        public bool TryReadSight(in SubjectRef observer, in SubjectRef subject, long tick, out SightReading reading)
        {
            reading = default;
            if (tick < currentTick || !tracks.TryGetValue((observer, subject), out var track)) return false;
            var profile = profiles(observer);
            var detail = detailFor(observer, subject);
            var status = detail == track.Detail && detail != AgentDetail.Unloaded
                ? track.StatusAt(tick) : SightStatus.Unknown;
            reading = new SightReading(status, detail, (float)track.DetectionAt(tick, profile),
                track.SampleTick, track.ExpiresTick, track.LastSeen, track.Id);
            return true;
        }

        public bool TryReadActorSample(in SubjectRef observer, in SubjectRef subject, long tick,
            out AgentPerceptionSample sample, out IReadOnlyList<string> descriptionTags)
        {
            sample = default;
            descriptionTags = Array.Empty<string>();
            if (!TryReadSight(observer, subject, tick, out var sight) || sight.Status != SightStatus.Visible ||
                sight.Detail != AgentDetail.Near || sight.LastSeen is not AgentWorldPoint lastSeen)
                return false;
            var track = tracks[(observer, subject)];
            var profile = profiles(observer);
            var recognized = track.Recognizes(profile) ? track.Evidence.RecognizableSubject : default;
            bool detailed = sight.Detection01 >= profile.DetailThreshold;
            sample = new AgentPerceptionSample(track.Observer, recognized, lastSeen, track.Id, sight.SampleTick,
                sight.ExpiresTick, sight.Detection01, StimulusChannel.Sight,
                detailed ? track.Signals : Array.Empty<PerceivedSignal>());
            if (detailed) descriptionTags = track.Tags;
            return true;
        }

        public bool IsAttentive(in SubjectRef observer, in SubjectRef subject, long tick)
        {
            if (!TryReadSight(observer, subject, tick, out var sight)) return false;
            var profile = profiles(observer);
            return sight.Detection01 >= (tracks[(observer, subject)].Attentive
                ? profile.ExitAttention : profile.EnterAttention);
        }

        private string NextId(in SubjectRef observer, AgentId observerId)
        {
            counters.TryGetValue(observer, out long previous);
            long next = checked(previous + 1);
            counters[observer] = next;
            return FormattableString.Invariant(
                $"{Uri.EscapeDataString(observerId.Value)}/{observer.Kind}/{Uri.EscapeDataString(observer.InstanceId)}/{observer.Generation}/{next}");
        }

        private static bool ValidSubject(in SubjectRef subject) =>
            Enum.IsDefined(typeof(SubjectKind), subject.Kind) && AppraisalReadings.IsId(subject.InstanceId) &&
            subject.Generation >= 0;

        private static int CompareFacts(AgentEvidence left, AgentEvidence right)
        {
            int time = left.ObservedTick.CompareTo(right.ObservedTick);
            return time != 0 ? time : StringComparer.Ordinal.Compare(left.ObservationId, right.ObservationId);
        }

        private static IReadOnlyList<PerceivedSignal> CopySightSignals(List<PerceivedSignal> candidates)
        {
            if (candidates.Count == 0) return Array.Empty<PerceivedSignal>();
            var filtered = new List<PerceivedSignal>(candidates.Count);
            foreach (var candidate in candidates)
            {
                var signal = candidate.Value;
                if ((candidate.Channels & StimulusChannel.Sight) == 0 ||
                    !AppraisalReadings.IsId(signal.SignalId) || !float.IsFinite(signal.Strength) || signal.Strength < 0)
                    continue;
                filtered.Add(new PerceivedSignal(new AgentSignalValue(signal.SignalId, signal.Strength,
                    AppraisalReadings.Copy(signal.QualifierIds)), StimulusChannel.Sight));
            }
            return filtered.AsReadOnly();
        }
    }
}
