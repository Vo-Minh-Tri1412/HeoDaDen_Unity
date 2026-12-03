using System;
using System.Collections.Generic;
using System.Linq;

namespace MochiGrove.Agents.Runtime.Letters
{
    public sealed class LetterMapClaim
    {
        public string ClaimId { get; }
        public string KindId { get; }
        public string LabelKey { get; }
        public string ObservationId { get; }
        public AgentWorldPoint Point { get; }
        public IReadOnlyList<AgentWorldPoint> RoutePoints { get; }
        public float RadiusMeters { get; }
        public float Confidence01 { get; }
        public long? ObservedTick { get; }
        public long? EvidenceExpiresTick { get; }
        public bool IsAuthored => ObservationId == null;

        public LetterMapClaim(string claimId, string kindId, string labelKey, AgentWorldPoint point,
            float radiusMeters, float confidence01, long? observedTick = null, long? evidenceExpiresTick = null,
            string observationId = null, IEnumerable<AgentWorldPoint> routePoints = null)
        {
            var route = routePoints?.ToArray() ?? Array.Empty<AgentWorldPoint>();
            if (!InformationReadings.HasId(claimId) || !InformationReadings.HasId(kindId) ||
                !InformationReadings.HasPoint(point) || !InformationReadings.NonNegative(radiusMeters) ||
                !InformationReadings.Normalized(confidence01) || observedTick < 0 ||
                evidenceExpiresTick < 0 || evidenceExpiresTick <= observedTick ||
                (observationId != null && (!InformationReadings.HasId(observationId) ||
                    !observedTick.HasValue || !evidenceExpiresTick.HasValue)) ||
                route.Any(value => !InformationReadings.HasPoint(value)))
                throw new ArgumentException("Invalid map claim.");

            ClaimId = claimId;
            KindId = kindId;
            LabelKey = labelKey;
            Point = point;
            RadiusMeters = radiusMeters;
            Confidence01 = confidence01;
            ObservedTick = observedTick;
            EvidenceExpiresTick = evidenceExpiresTick;
            ObservationId = observationId;
            RoutePoints = Array.AsReadOnly(route);
        }

        internal static LetterMapClaim FromObservation(string claimId, string labelKey, in AgentEvidence evidence) =>
            new(claimId, evidence.EvidenceTypeId, labelKey, evidence.Location, evidence.UncertaintyMeters,
                evidence.Confidence01, evidence.ObservedTick, evidence.ExpiresTick, evidence.ObservationId);
    }
}
