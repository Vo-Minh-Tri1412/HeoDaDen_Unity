using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    internal static class InformationReadings
    {
        internal static bool HasId(string value) => !string.IsNullOrWhiteSpace(value);
        internal static bool NonNegative(float value) => float.IsFinite(value) && value >= 0;
        internal static bool Normalized(float value) => NonNegative(value) && value <= 1;
        internal static bool HasChannels(StimulusChannel channels) =>
            channels != StimulusChannel.None &&
            (channels & ~(StimulusChannel.Sight | StimulusChannel.Hearing | StimulusChannel.Scent)) == 0;

        internal static bool HasPoint(in AgentWorldPoint point) =>
            HasId(point.RegionId) && float.IsFinite(point.Position.x) &&
            float.IsFinite(point.Position.y) && float.IsFinite(point.Position.z);

        internal static long AddTicks(long tick, int duration) =>
            tick > long.MaxValue - duration ? long.MaxValue : tick + duration;

        internal static T[] SortedCopy<T>(IEnumerable<T> records, Comparison<T> comparison)
        {
            var result = new List<T>(records).ToArray();
            Array.Sort(result, comparison);
            return result;
        }

        internal static bool IsObservation(in AgentEvidence evidence)
        {
            if (!HasId(evidence.ObservationId) || !HasId(evidence.EvidenceTypeId) ||
                !evidence.Observer.IsValid || !HasPoint(evidence.Location) ||
                !Normalized(evidence.Confidence01) || !NonNegative(evidence.UncertaintyMeters) ||
                evidence.ObservedTick < 0 || evidence.ExpiresTick <= evidence.ObservedTick)
                return false;

            switch (evidence.Kind)
            {
                case AgentEvidenceKind.IndirectClue:
                    return !evidence.RecognizedSubject.IsValid && HasChannels(evidence.Channel);
                case AgentEvidenceKind.UnidentifiedSight:
                    return !evidence.RecognizedSubject.IsValid && evidence.Channel == StimulusChannel.Sight;
                case AgentEvidenceKind.ConfirmedSighting:
                    return evidence.RecognizedSubject.IsValid && evidence.Channel == StimulusChannel.Sight;
                default:
                    return false;
            }
        }

        internal static bool SamePoint(in AgentWorldPoint first, in AgentWorldPoint second) =>
            string.Equals(first.RegionId, second.RegionId, StringComparison.Ordinal) &&
            first.Position.Equals(second.Position);

        internal static bool SameObservation(in AgentEvidence first, in AgentEvidence second) =>
            first.ObservationId == second.ObservationId && first.Kind == second.Kind &&
            first.EvidenceTypeId == second.EvidenceTypeId && first.Observer.Equals(second.Observer) &&
            first.RecognizedSubject.Equals(second.RecognizedSubject) && SamePoint(first.Location, second.Location) &&
            first.UncertaintyMeters == second.UncertaintyMeters && first.Channel == second.Channel &&
            first.Confidence01 == second.Confidence01 && first.ObservedTick == second.ObservedTick &&
            first.ExpiresTick == second.ExpiresTick;
    }
}
