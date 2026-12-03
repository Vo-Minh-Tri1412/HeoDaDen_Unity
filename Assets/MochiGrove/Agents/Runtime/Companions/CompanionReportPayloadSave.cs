using System;
using System.Linq;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.Companions
{
    [Serializable]
    public sealed class CompanionReportPayloadSave
    {
        public string id, kind, region, subject, reasonId, requestId;
        public Vector3 position;
        public long observed, expires;
        public float confidence, radius;
        public AgentEvidenceKind evidenceKind;
        public StimulusChannel channel;
        public string[] tags;

        internal AgentWorldPoint Point => new(region, position);

        internal static CompanionReportPayloadSave From(in AgentEvidence value) => new()
        {
            id = value.ObservationId, kind = value.EvidenceTypeId, region = value.Location.RegionId,
            position = value.Location.Position, subject = value.RecognizedSubject.Value,
            observed = value.ObservedTick, expires = value.ExpiresTick, confidence = value.Confidence01,
            radius = value.UncertaintyMeters, evidenceKind = value.Kind, channel = value.Channel
        };

        internal static CompanionReportPayloadSave From(in AgentEncounter value) => new()
        {
            id = value.EncounterId, region = value.Location.RegionId, position = value.Location.Position,
            subject = value.RecognizedTarget.Value, observed = value.ObservedTick, expires = value.ExpiresTick,
            confidence = value.Confidence01, tags = value.DescriptionTags?.ToArray()
        };

        internal static CompanionReportPayloadSave From(in CompanionNotice value) => new()
        {
            id = value.NoticeId, kind = value.KindId, region = value.SubjectArea.RegionId,
            position = value.SubjectArea.Position, observed = value.ObservedTick, radius = value.RadiusMeters,
            reasonId = value.ReasonId, requestId = value.RequestId
        };

        internal AgentEvidence Evidence(AgentId author) => new(id, evidenceKind, kind, author,
            OptionalId(subject), Point, radius, channel, confidence, observed, expires);

        internal AgentEncounter Encounter(AgentId author) => new(id, author, OptionalId(subject), Point,
            observed, expires, confidence, tags);

        internal CompanionNotice Notice(AgentId author) => new(id, kind, requestId, reasonId, author, Point, radius, observed);

        private static AgentId OptionalId(string id) => string.IsNullOrEmpty(id) ? default : new AgentId(id);
    }
}
