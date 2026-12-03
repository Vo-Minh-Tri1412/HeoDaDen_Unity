using System;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal struct AgentEvidenceSave
    {
        public string id, type, observer, subject, region;
        public AgentEvidenceKind kind;
        public Vector3 position;
        public float uncertainty, confidence;
        public StimulusChannel channel;
        public long observed, expires;

        internal AgentEvidenceSave(AgentEvidence value)
        {
            id = value.ObservationId;
            type = value.EvidenceTypeId;
            observer = value.Observer.Value;
            subject = value.RecognizedSubject.Value;
            region = value.Location.RegionId;
            kind = value.Kind;
            position = value.Location.Position;
            uncertainty = value.UncertaintyMeters;
            confidence = value.Confidence01;
            channel = value.Channel;
            observed = value.ObservedTick;
            expires = value.ExpiresTick;
        }

        internal AgentEvidence ToEvidence() => new(id, kind, type, new AgentId(observer),
            string.IsNullOrEmpty(subject) ? default : new AgentId(subject), new AgentWorldPoint(region, position),
            uncertainty, channel, confidence, observed, expires);
    }
}
