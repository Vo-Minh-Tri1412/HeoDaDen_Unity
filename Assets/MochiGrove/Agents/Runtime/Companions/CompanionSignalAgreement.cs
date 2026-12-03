using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.Companions
{
    [Serializable]
    public struct CompanionSignalAgreement
    {
        public string evidenceTypeId, region;
        public Vector3 center;
        public float radiusMeters;
        public long start, end;
        public bool keepPost;

        public bool IsValid => InformationReadings.HasId(evidenceTypeId) &&
            InformationReadings.HasPoint(new AgentWorldPoint(region, center)) &&
            InformationReadings.NonNegative(radiusMeters) && start >= 0 && end > start;

        internal bool Matches(in AgentEvidence observed) =>
            observed.EvidenceTypeId == evidenceTypeId && observed.ObservedTick >= start &&
            observed.ObservedTick < end && observed.Location.RegionId == region &&
            (observed.Location.Position - center).sqrMagnitude <= radiusMeters * radiusMeters;
    }
}
