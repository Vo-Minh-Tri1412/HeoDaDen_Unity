using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime.Companions
{
    public sealed class CompanionRouteRisk
    {
        private readonly float confidence;
        private readonly long freshTicks;
        private readonly HashSet<(int Segment, string Contact)> seen = new();
        private readonly Dictionary<int, int> totals = new();

        public float SegmentLengthMeters { get; }

        public CompanionRouteRisk(float segmentLengthMeters, float confidence, long freshTicks)
        {
            if (!InformationReadings.NonNegative(segmentLengthMeters) || segmentLengthMeters == 0 ||
                !InformationReadings.Normalized(confidence) || freshTicks <= 0)
                throw new ArgumentException("Invalid contact evaluation tuning.");
            SegmentLengthMeters = segmentLengthMeters;
            this.confidence = confidence;
            this.freshTicks = freshTicks;
        }

        // Navigation supplies segment indexes for the authored segment length.
        public int GuardLowerBound(AgentId knower, IReadOnlyList<CompanionGuardContact> contacts, long tick)
        {
            var maximum = 0;
            seen.Clear();
            totals.Clear();
            for (var index = 0; index < contacts.Count; index++)
            {
                var contact = contacts[index];
                if (!contact.Knower.Equals(knower) || contact.ObservedTick < 0 ||
                    contact.KnownSinceTick < contact.ObservedTick || contact.KnownSinceTick > tick ||
                    tick - contact.ObservedTick > freshTicks || contact.Segment < 0 ||
                    !InformationReadings.Normalized(contact.Confidence) || contact.Confidence < confidence ||
                    !InformationReadings.HasId(contact.ContactKey) || !seen.Add((contact.Segment, contact.ContactKey)))
                    continue;
                totals.TryGetValue(contact.Segment, out var count);
                totals[contact.Segment] = ++count;
                maximum = Math.Max(maximum, count);
            }
            return maximum;
        }
    }
}
