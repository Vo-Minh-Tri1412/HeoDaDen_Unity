using System;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct SightEvidenceProfile
    {
        public string EvidenceTypeId { get; }
        public AgentId RecognizableSubject { get; }
        public float UncertaintyMeters { get; }
        public float MinimumDetection { get; }
        public float MinimumPrimaryQuality { get; }

        public SightEvidenceProfile(string evidenceTypeId, AgentId recognizableSubject, float uncertaintyMeters,
            float minimumDetection = 0, float minimumPrimaryQuality = 0)
        {
            if (!AppraisalReadings.IsId(evidenceTypeId) || !float.IsFinite(uncertaintyMeters) || uncertaintyMeters < 0 ||
                !AppraisalReadings.Is01(minimumDetection) || !AppraisalReadings.Is01(minimumPrimaryQuality))
                throw new ArgumentException("Invalid sight evidence definition.");
            (EvidenceTypeId, RecognizableSubject, UncertaintyMeters) =
                (evidenceTypeId, recognizableSubject, uncertaintyMeters);
            (MinimumDetection, MinimumPrimaryQuality) = (minimumDetection, minimumPrimaryQuality);
        }
    }
}
