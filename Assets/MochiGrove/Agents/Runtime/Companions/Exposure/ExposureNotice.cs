using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Companions.Exposure
{
    /// <summary>A projection of what reached the companion. The fact owner qualifies the projection before admission.</summary>
    public readonly struct ExposureNotice
    {
        public readonly string AttemptId, IncidentId, EvidenceId;
        public readonly SubjectRef Companion, Partner;
        public readonly ExposureStage Stage;
        public readonly int KnownLevel;
        public readonly long KnownTick, ExpiresTick, CaptureId;
        public readonly SubjectRef? Witness;
        public readonly AgentWorldPoint? LastKnownPoint;
        public readonly bool Careless;

        public ExposureNotice(string attemptId, string incidentId, string evidenceId, SubjectRef companion,
            SubjectRef partner, ExposureStage stage, int knownLevel, long knownTick, long expiresTick,
            SubjectRef? witness = null, AgentWorldPoint? lastKnownPoint = null, bool careless = false, long captureId = 0)
        {
            (AttemptId, IncidentId, EvidenceId, Companion, Partner) = (attemptId, incidentId, evidenceId, companion, partner);
            (Stage, KnownLevel, KnownTick, ExpiresTick) = (stage, knownLevel, knownTick, expiresTick);
            (Witness, LastKnownPoint, Careless, CaptureId) = (witness, lastKnownPoint, careless, captureId);
        }
    }
}
