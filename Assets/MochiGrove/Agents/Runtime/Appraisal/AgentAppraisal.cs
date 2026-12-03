using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public sealed partial class AgentAppraisal : IAgentAppraisal
    {
        private static readonly IComparer<AgentAttention> ObserverOrder = Comparer<AgentAttention>.Create(
            (left, right) => StringComparer.Ordinal.Compare(left.Observer.Value, right.Observer.Value));

        private readonly AgentSignalSource source;
        private readonly EncounterMemory memory;
        private readonly Dictionary<AppraisalProfile, AppraisalProfileBinding> bindings = new();
        private readonly Dictionary<string, AppraisalProfile> profiles = new(StringComparer.Ordinal);
        private readonly Dictionary<(AgentId Observer, string TrackId), AppraisalTrack> tracks = new();
        private readonly Dictionary<AgentId, (AgentId Target, long FirstTick, long LatestTick, bool Confirmed)> knownSight = new();
        private readonly Dictionary<AgentId, AgentEvidence> investigations = new();
        // Projection only. Appraisal state is looked up by the observer's local track.
        private readonly Dictionary<AgentId, Dictionary<AgentId, string>> projectedTracks = new();
        private readonly List<AgentEncounter> matches = new();
        private readonly List<string> memoryTags = new();
        private readonly List<(AgentId Observer, string TrackId)> discardedTracks = new();
        private long oldestSampleTick;

        public AgentAppraisal(AgentSignalSource source, EncounterMemory memory)
        {
            this.source = source ?? throw new ArgumentNullException(nameof(source));
            this.memory = memory ?? throw new ArgumentNullException(nameof(memory));
        }

        public void RegisterProfile(AppraisalProfile profile)
        {
            if (!profile) throw new ArgumentNullException(nameof(profile));
            if (bindings.ContainsKey(profile)) return;

            var binding = new AppraisalProfileBinding(profile, source);
            string archetypeId = profile.Archetype.ContentId;
            if (!profiles.TryAdd(archetypeId, profile))
                throw new InvalidOperationException("Duplicate appraisal profile for archetype: " + archetypeId);
            bindings.Add(profile, binding);
        }

        public bool TryGetProfile(string archetypeId, out AppraisalProfile profile)
        {
            profile = null;
            return archetypeId != null && profiles.TryGetValue(archetypeId, out profile) && profile;
        }

        public AppraisalDecision Evaluate(AgentId perceivedActor, AgentWorldPoint observerPosition,
            in AgentPerceptionSample perception, in AppraisalContext context, AppraisalProfile profile,
            string currentIntentId) =>
            EvaluateAt(perception.SampleTick, perceivedActor, observerPosition, perception, context, profile, currentIntentId);

        /// <summary>Use the host's evaluation tick for a cached sample and pass only the sampler's perceived tags.</summary>
        public AppraisalDecision EvaluateAt(long tick, AgentId perceivedActor, AgentWorldPoint observerPosition,
            in AgentPerceptionSample perception, in AppraisalContext context, AppraisalProfile profile,
            string currentIntentId, IReadOnlyList<string> descriptionTags = null)
        {
            if (episodePolicy != null)
                return EvaluateSightEpisode(tick, perceivedActor, observerPosition, perception, context, profile,
                    currentIntentId, descriptionTags);

            if (!perception.Observer.IsValid || !AppraisalReadings.IsId(perception.TrackId) ||
                perception.SampleTick < oldestSampleTick || perception.SampleTick > tick)
                return default;

            if (perception.Channels == StimulusChannel.None)
            {
                EndPerception(perception.Observer, perception.TrackId, perception.SampleTick);
                return default;
            }

            if (tick >= perception.ExpiresTick || !perceivedActor.IsValid ||
                !AppraisalReadings.IsWorldPoint(observerPosition) ||
                !AppraisalReadings.IsWorldPoint(perception.PerceivedPosition) ||
                !AppraisalReadings.Is01(perception.Detection01) ||
                !AppraisalReadings.HasUsableChannels(perception.Channels))
                return default;

            var key = (perception.Observer, perception.TrackId);
            var attitude = AgentAttitude.Normal;
            if (tracks.TryGetValue(key, out var previous))
            {
                if (perception.SampleTick < previous.LatestTick ||
                    (perception.SampleTick == previous.LatestTick && previous.EndedTick >= 0))
                    return default;
                if (perception.SampleTick == previous.Attention.SampleTick)
                    return previous.IsCurrent(tick) ? previous.Decision : default;
                if (previous.IsCurrent(perception.SampleTick)) attitude = previous.Decision.Attitude;
            }

            RegisterProfile(profile);
            var recalledContext = Recall(tick, perception, context, descriptionTags);
            var decision = bindings[profile].Decide(attitude, perception, recalledContext, currentIntentId);
            var attention = new AgentAttention(perception.Observer, perceivedActor, observerPosition, decision.Attitude,
                perception.Detection01, perception.SampleTick, perception.ExpiresTick);
            if (previous.Attention.ObservedActor.IsValid && !previous.Attention.ObservedActor.Equals(perceivedActor))
                RemoveProjection(previous.Attention.ObservedActor, perception.Observer, perception.TrackId);
            tracks[key] = new AppraisalTrack(attention, decision, -1, perception.SampleTick);
            Project(attention, perception.TrackId);
            return decision;
        }

        public void EndPerception(AgentId observer, string trackId, long tick)
        {
            if (!observer.IsValid || !AppraisalReadings.IsId(trackId) || tick < oldestSampleTick) return;
            var key = (observer, trackId);
            bool exists = tracks.TryGetValue(key, out var track);
            if (exists && tick < track.LatestTick) return;

            long firstMissTick = exists && track.EndedTick >= 0 ? track.EndedTick : tick;
            tracks[key] = new AppraisalTrack(track.Attention, track.Decision, firstMissTick, tick);
            if (episodes.TryGetValue(key, out var episode)) episode.EndBasis(tick);
        }

        /// <summary>Confirms an identifiable target only after sustained qualified sight.</summary>
        public bool ObserveKnownTarget(AgentId observer, AgentId target, in AgentWorldPoint point, long tick,
            int recognitionTicks, int memoryTicks)
        {
            if (!observer.IsValid || !target.IsValid || !AppraisalReadings.IsWorldPoint(point) ||
                tick < oldestSampleTick || recognitionTicks < 0 || memoryTicks < 1)
                return false;
            if (knownSight.TryGetValue(observer, out var sight) && tick < sight.LatestTick) return false;
            if (!sight.Target.Equals(target)) sight = (target, tick, tick, false);
            if (!sight.Confirmed && tick - sight.FirstTick >= recognitionTicks)
            {
                sight.Confirmed = true;
                memory.RecordFirsthand(new AgentEncounter($"sight:{target}:{sight.FirstTick}", observer, target,
                    point, tick, tick + memoryTicks, 1, null));
            }
            sight.LatestTick = tick;
            knownSight[observer] = sight;
            return sight.Confirmed;
        }

        public bool HasKnownTargetInSight(AgentId observer) => knownSight.ContainsKey(observer);

        public void EndKnownTargetSight(AgentId observer) => knownSight.Remove(observer);

        public void Investigate(AgentId investigator, in AgentEvidence evidence)
        {
            if (!investigator.IsValid || evidence.Kind != AgentEvidenceKind.IndirectClue ||
                !AppraisalReadings.IsWorldPoint(evidence.Location) || evidence.ObservedTick < oldestSampleTick ||
                evidence.ExpiresTick <= evidence.ObservedTick ||
                investigations.TryGetValue(investigator, out var current) && current.ObservedTick > evidence.ObservedTick)
                return;
            investigations[investigator] = evidence;
        }

        public bool TryGetInvestigation(AgentId investigator, long tick, out AgentEvidence evidence) =>
            investigations.TryGetValue(investigator, out evidence) && evidence.ObservedTick <= tick && tick < evidence.ExpiresTick;

        public bool TryGetAttention(AgentId observer, AgentId actor, long tick, out AgentAttention attention)
        {
            attention = default;
            if (!projectedTracks.TryGetValue(actor, out var observers) || !observers.TryGetValue(observer, out var trackId))
                return false;

            var track = tracks[(observer, trackId)];
            if (!track.IsCurrent(tick)) return false;
            attention = track.Attention;
            return true;
        }

        public void CollectObservers(AgentId actor, long tick, List<AgentAttention> destination)
        {
            if (!projectedTracks.TryGetValue(actor, out var observers)) return;
            int start = destination.Count;
            foreach (var (observer, trackId) in observers)
            {
                var track = tracks[(observer, trackId)];
                if (track.IsCurrent(tick)) destination.Add(track.Attention);
            }
            destination.Sort(start, destination.Count - start, ObserverOrder);
        }

        /// <summary>Release inactive tracks once the host guarantees it has consumed or discarded earlier samples.</summary>
        public void DiscardBefore(long tick)
        {
            if (tick <= oldestSampleTick) return;
            oldestSampleTick = tick;
            discardedTracks.Clear();
            foreach (var (key, track) in tracks)
            {
                if (track.EndedTick >= 0 ? track.LatestTick < tick : track.Attention.ExpiresTick <= tick)
                    discardedTracks.Add(key);
            }
            foreach (var key in discardedTracks)
            {
                RemoveProjection(tracks[key].Attention.ObservedActor, key.Observer, key.TrackId);
                tracks.Remove(key);
            }
            foreach (var entry in episodes)
                if (entry.Value.CanDiscard(tick)) discardedTracks.Add(entry.Key);
            foreach (var key in discardedTracks)
                if (episodes.TryGetValue(key, out var episode) && episode.CanDiscard(tick)) episodes.Remove(key);
        }

        private AppraisalContext Recall(long tick, in AgentPerceptionSample perception, in AppraisalContext context,
            IReadOnlyList<string> descriptionTags)
        {
            var recognized = (perception.Channels & StimulusChannel.Sight) != 0 ? perception.RecognizedTarget : default;
            if (!recognized.IsValid && (descriptionTags?.Count ?? 0) == 0) return context;
            matches.Clear();
            memory.CollectMatches(perception.Observer, perception.SampleTick, tick, recognized,
                descriptionTags, matches);
            if (matches.Count == 0) return context;

            memoryTags.Clear();
            if (context.MemoryTags != null)
                for (int i = 0; i < context.MemoryTags.Count; i++) memoryTags.Add(context.MemoryTags[i]);
            foreach (var match in matches) memoryTags.AddRange(match.DescriptionTags);
            return new AppraisalContext(context.RelationId, context.TemperamentId, memoryTags, context.PlaceTags, context.WorldHour);
        }

        private void Project(in AgentAttention attention, string trackId)
        {
            if (!projectedTracks.TryGetValue(attention.ObservedActor, out var observers))
            {
                observers = new Dictionary<AgentId, string>();
                projectedTracks.Add(attention.ObservedActor, observers);
            }

            if (observers.TryGetValue(attention.Observer, out string currentId) && currentId != trackId)
            {
                long currentTick = tracks[(attention.Observer, currentId)].Attention.SampleTick;
                if (currentTick > attention.SampleTick || currentTick == attention.SampleTick &&
                    StringComparer.Ordinal.Compare(currentId, trackId) < 0)
                    return;
            }
            observers[attention.Observer] = trackId;
        }

        private void RemoveProjection(AgentId actor, AgentId observer, string trackId)
        {
            if (!projectedTracks.TryGetValue(actor, out var observers) ||
                !observers.TryGetValue(observer, out string projectedTrackId) || projectedTrackId != trackId)
                return;
            observers.Remove(observer);
            if (observers.Count == 0) projectedTracks.Remove(actor);
        }
    }
}
