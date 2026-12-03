using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.Claims
{
    [Serializable]
    public struct EvidenceCriterion
    {
        [SerializeField] private string typeId;
        [SerializeField] private AgentEvidenceKind kind;
        [SerializeField, Range(0f, 1f)] private float minimumConfidence;

        public string TypeId => typeId;
        public AgentEvidenceKind Kind => kind;
        public float MinimumConfidence => minimumConfidence;
        public bool IsValid => !string.IsNullOrWhiteSpace(typeId) && Enum.IsDefined(typeof(AgentEvidenceKind), kind) &&
            float.IsFinite(minimumConfidence) && minimumConfidence >= 0f && minimumConfidence <= 1f;

        public EvidenceCriterion(string typeId, AgentEvidenceKind kind, float minimumConfidence)
        {
            (this.typeId, this.kind, this.minimumConfidence) = (typeId, kind, minimumConfidence);
            if (!IsValid)
                throw new ArgumentException("Invalid evidence criterion.");
        }

        public bool Matches(in AgentEvidence evidence) =>
            TypeId == evidence.EvidenceTypeId && Kind == evidence.Kind &&
            float.IsFinite(evidence.Confidence01) && evidence.Confidence01 >= MinimumConfidence &&
            evidence.Confidence01 <= 1;
    }
}
