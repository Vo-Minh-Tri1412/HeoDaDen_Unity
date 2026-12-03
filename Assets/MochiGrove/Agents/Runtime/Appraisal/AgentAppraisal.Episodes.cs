using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public sealed partial class AgentAppraisal
    {
        private readonly AppraisalEpisodePolicy episodePolicy;
        private Dictionary<(AgentId Observer, string TrackId), AppraisalEpisode> episodes = new();
        private Dictionary<(AgentId Recipient, string ObservationId), (AgentEvidence Evidence, long KnownTick)> authenticated = new();

        public AgentAppraisal(AgentSignalSource source, EncounterMemory memory, AppraisalEpisodePolicy episodePolicy)
            : this(source, memory) =>
            this.episodePolicy = episodePolicy ?? throw new ArgumentNullException(nameof(episodePolicy));

        // Subscribe this to the session's authoritative Observed stream.
        public bool AcceptObservation(in AgentEvidence evidence) =>
            episodePolicy != null && ValidEvidence(evidence) &&
            authenticated.TryAdd((evidence.Observer, evidence.ObservationId), (evidence, evidence.ObservedTick));

        public bool KnowsEvidence(AgentId recipient, in AgentEvidence evidence, long tick) =>
            AppraisalReadings.IsId(evidence.ObservationId) &&
            authenticated.TryGetValue((recipient, evidence.ObservationId), out var accepted) &&
            InformationReadings.SameObservation(accepted.Evidence, evidence) &&
            tick >= accepted.KnownTick && tick < evidence.ExpiresTick;

        public bool AcceptClueReceipt(IReportDelivery delivery, string reportId, AgentId recipient)
        {
            if (episodePolicy == null || delivery == null || !AppraisalReadings.IsId(reportId) ||
                !delivery.TryGetReceipt(reportId, recipient, out var receipt) ||
                !receipt.Delivery.Recipient.Equals(recipient) || receipt.Delivery.Report.ReportId != reportId ||
                receipt.Delivery.Report.Evidence is not AgentEvidence evidence || !ValidEvidence(evidence) ||
                !receipt.Delivery.Report.OriginalObserver.Equals(evidence.Observer) ||
                receipt.ReceivedTick < evidence.ObservedTick || receipt.ReceivedTick >= evidence.ExpiresTick ||
                receipt.ReceivedTick < receipt.Delivery.QueuedTick ||
                receipt.ReceivedTick >= receipt.Delivery.Report.ExpiresTick)
                return false;
            memory.AcceptReport(receipt);
            return authenticated.TryAdd((recipient, evidence.ObservationId), (evidence, receipt.ReceivedTick));
        }

        public AppraisalDecision EvaluateClue(AgentId recipient, long tick, in AgentEvidence evidence,
            in AppraisalContext context, AppraisalProfile profile, string currentIntentId)
        {
            if (episodePolicy == null || !recipient.IsValid || tick < oldestSampleTick ||
                !KnowsEvidence(recipient, evidence, tick))
                return default;

            var observed = authenticated[(recipient, evidence.ObservationId)];
            string focusId = "clue/" + evidence.ObservationId;
            var episode = GetEpisode(recipient, focusId, profile);
            if (tick < episode.LastTick) return default;

            IReadOnlyList<PerceivedSignal> signals = Array.Empty<PerceivedSignal>();
            if (source.TryGetDefinition(evidence.EvidenceTypeId, out var definition) &&
                (definition.Channels & evidence.Channel) != 0)
                signals = new[] { new PerceivedSignal(
                    new AgentSignalValue(evidence.EvidenceTypeId, evidence.Confidence01, null), evidence.Channel) };
            var sample = new AgentPerceptionSample(recipient, default, evidence.Location, focusId,
                observed.KnownTick, evidence.ExpiresTick, evidence.Confidence01, evidence.Channel, signals);
            episode.Observe(tick, evidence.ExpiresTick);
            return bindings[profile].DecideEpisode(episode, tick, sample, context, currentIntentId, episodePolicy, false);
        }

        public bool TryReadDisposition(AgentId observer, string trackId, long tick, out AgentAttitude attitude)
        {
            attitude = AgentAttitude.Normal;
            if (trackId == null) return false;
            if (episodes.TryGetValue((observer, trackId), out var episode) &&
                tick >= episode.LastTick && !episode.CanDiscard(tick))
            {
                attitude = episode.AttitudeAt(tick);
                return true;
            }
            if (tracks.TryGetValue((observer, trackId), out var legacy) && legacy.IsCurrent(tick))
            {
                attitude = legacy.Decision.Attitude;
                return true;
            }
            return false;
        }

        public AgentAttitude ReadAlert(AgentId observer, long tick)
        {
            var attitude = AgentAttitude.Normal;
            foreach (var (key, episode) in episodes)
            {
                if (!observer.Equals(key.Observer) || tick < episode.LastTick) continue;
                var local = episode.AttitudeAt(tick);
                if (local > attitude) attitude = local;
            }
            return attitude;
        }

        private AppraisalDecision EvaluateSightEpisode(long tick, AgentId actor, AgentWorldPoint observerPosition,
            in AgentPerceptionSample sight, in AppraisalContext context, AppraisalProfile profile,
            string currentIntentId, IReadOnlyList<string> descriptionTags)
        {
            if (!sight.Observer.IsValid || !AppraisalReadings.IsId(sight.TrackId) ||
                sight.SampleTick < oldestSampleTick || sight.SampleTick > tick)
                return default;
            if (sight.Channels == StimulusChannel.None)
            {
                EndPerception(sight.Observer, sight.TrackId, tick);
                return default;
            }
            if (tick >= sight.ExpiresTick || sight.Channels != StimulusChannel.Sight || !actor.IsValid ||
                !AppraisalReadings.IsWorldPoint(observerPosition) ||
                !AppraisalReadings.IsWorldPoint(sight.PerceivedPosition) || !AppraisalReadings.Is01(sight.Detection01))
                return default;

            var key = (sight.Observer, sight.TrackId);
            tracks.TryGetValue(key, out var previous);
            var episode = GetEpisode(sight.Observer, sight.TrackId, profile);
            if (tick < episode.LastTick || sight.SampleTick < previous.Attention.SampleTick ||
                previous.EndedTick >= 0 && sight.SampleTick < previous.EndedTick)
                return default;

            episode.Observe(tick, sight.ExpiresTick);
            var recalled = Recall(tick, sight, context, descriptionTags);
            var decision = bindings[profile].DecideEpisode(episode, tick, sight, recalled, currentIntentId, episodePolicy, true);
            var attention = new AgentAttention(sight.Observer, actor, observerPosition, decision.Attitude,
                sight.Detection01, sight.SampleTick, sight.ExpiresTick);
            if (previous.Attention.ObservedActor.IsValid && !previous.Attention.ObservedActor.Equals(actor))
                RemoveProjection(previous.Attention.ObservedActor, sight.Observer, sight.TrackId);
            tracks[key] = new AppraisalTrack(attention, decision, -1, tick);
            Project(attention, sight.TrackId);
            return decision;
        }

        private AppraisalEpisode GetEpisode(AgentId observer, string id, AppraisalProfile profile)
        {
            RegisterProfile(profile);
            var key = (observer, id);
            if (!episodes.TryGetValue(key, out var episode))
            {
                episode = new AppraisalEpisode(profile, bindings[profile].RuleCount);
                episodes.Add(key, episode);
            }
            else if (episode.Profile != profile)
                throw new InvalidOperationException("An active Appraisal episode changed profile: " + id);
            return episode;
        }

        internal static bool ValidEvidence(in AgentEvidence evidence) =>
            evidence.Observer.IsValid && AppraisalReadings.IsId(evidence.ObservationId) &&
            AppraisalReadings.IsId(evidence.EvidenceTypeId) && AppraisalReadings.IsWorldPoint(evidence.Location) &&
            AppraisalReadings.HasUsableChannels(evidence.Channel) && AppraisalReadings.Is01(evidence.Confidence01) &&
            float.IsFinite(evidence.UncertaintyMeters) && evidence.UncertaintyMeters >= 0 &&
            evidence.ObservedTick >= 0 && evidence.ExpiresTick > evidence.ObservedTick;
    }
}
