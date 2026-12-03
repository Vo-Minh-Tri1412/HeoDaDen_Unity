using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    public sealed partial class AgentPerception
    {
        private Dictionary<(SubjectRef Observer, string TraceId), (AgentEvidence First, TraceEstimate Latest)> sensed = new();

        public void SenseTrace(in SubjectRef observer, in AgentTraceCandidate candidate, long tick)
        {
            var trace = candidate.Trace;
            if (tick < currentTick || !ValidSubject(observer) || !AppraisalReadings.IsId(trace.TraceId) ||
                !AppraisalReadings.IsId(trace.KindId) || tick < trace.RefreshedTick || tick >= trace.ExpiresTick ||
                !float.IsFinite(trace.Intensity) || trace.Intensity <= 0 ||
                !float.IsFinite(candidate.EffectiveRangeMeters) || candidate.EffectiveRangeMeters <= 0 ||
                !float.IsFinite(candidate.DistanceMeters) || candidate.DistanceMeters < 0 ||
                candidate.DistanceMeters >= candidate.EffectiveRangeMeters ||
                detailFor(observer, observer) == AgentDetail.Unloaded)
                return;
            Advance(tick);

            var observerId = observerIds(observer);
            if (!observerId.IsValid) return;
            var profile = profiles(observer);
            float strength = trace.Intensity * (1 - candidate.DistanceMeters / candidate.EffectiveRangeMeters);
            var bestChannel = StimulusChannel.None;
            AgentWorldPoint bestPoint = default;
            float bestConfidence = 0, bestRadius = 0;
            QualifyTrace(observer, candidate, tick, profile, StimulusChannel.Sight, profile.TraceSightThreshold,
                strength, ref bestChannel, ref bestPoint, ref bestConfidence, ref bestRadius);
            QualifyTrace(observer, candidate, tick, profile, StimulusChannel.Hearing, profile.Senses.hearingThreshold,
                strength, ref bestChannel, ref bestPoint, ref bestConfidence, ref bestRadius);
            QualifyTrace(observer, candidate, tick, profile, StimulusChannel.Scent, profile.Senses.scentThreshold,
                strength, ref bestChannel, ref bestPoint, ref bestConfidence, ref bestRadius);
            if (bestChannel == StimulusChannel.None) return;

            var key = (observer, trace.TraceId);
            bool seen = sensed.TryGetValue(key, out var record);
            long expiresTick = tick + Math.Min(profile.EvidenceLifetimeTicks, long.MaxValue - tick);
            string id = seen ? record.First.ObservationId : NextId(observer, observerId) + ":clue";
            var first = record.First;
            if (!seen)
            {
                first = new AgentEvidence(id, AgentEvidenceKind.IndirectClue, trace.KindId, observerId, default,
                    bestPoint, bestRadius, bestChannel, bestConfidence, tick, expiresTick);
                pending.Add(first);
            }
            sensed[key] = (first, new TraceEstimate(id, bestPoint, bestRadius, bestChannel, bestConfidence, tick, expiresTick));
        }

        public bool TryReadTraceEstimate(in SubjectRef observer, string traceId, long tick, out TraceEstimate estimate)
        {
            estimate = default;
            if (traceId == null || !sensed.TryGetValue((observer, traceId), out var record) ||
                tick < record.Latest.SampleTick || tick >= record.Latest.ExpiresTick)
                return false;
            estimate = record.Latest;
            return true;
        }

        private void QualifyTrace(in SubjectRef observer, in AgentTraceCandidate candidate, long tick,
            PerceptionProfile profile, StimulusChannel channel, float threshold, float strength,
            ref StimulusChannel bestChannel, ref AgentWorldPoint bestPoint, ref float bestConfidence,
            ref float bestRadius)
        {
            var trace = candidate.Trace;
            if ((trace.Channels & channel) == 0) return;
            var channelTrace = new AgentTrace(trace.TraceId, trace.KindId, trace.Location, default, trace.CreatedTick,
                trace.RefreshedTick, trace.ExpiresTick, channel, trace.Intensity, trace.RangeMeters, trace.Cover01);
            var channelCandidate = new AgentTraceCandidate(channelTrace, candidate.DistanceMeters,
                candidate.EffectiveRangeMeters);
            if (!world.TryReadTracePath(observer, channelCandidate, tick, out float transmission, out var point,
                    out float radius) || !AppraisalReadings.Is01(transmission) || !AppraisalReadings.IsWorldPoint(point) ||
                !float.IsFinite(radius) || radius < 0)
                return;

            float confidence = Math.Clamp(strength * transmission, 0, 1);
            if (confidence <= bestConfidence || confidence < threshold) return;
            if (channel == StimulusChannel.Hearing || channel == StimulusChannel.Scent)
            {
                float cell = profile.HearingCellMaxMeters -
                    (profile.HearingCellMaxMeters - profile.HearingCellMinMeters) * confidence;
                point = StealthTraceRules.Quantize(point, cell, ref radius);
            }
            bestChannel = channel;
            bestPoint = point;
            bestConfidence = confidence;
            bestRadius = radius;
        }
    }
}
