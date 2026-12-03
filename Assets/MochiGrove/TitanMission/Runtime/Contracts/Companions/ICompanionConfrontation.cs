using System;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Runtime
{
    /// <summary>MissionFlow owns incident joins and duel decisions consumed by Integration and recovery.</summary>
    public interface ICompanionConfrontation
    {
        bool RecordMercy(string attemptId, string incidentId, in AgentEvidence identification,
            in PhysicalActionOutcome release);
        bool TryOpen(string incidentId, string knownEvidenceId, string meetingFactId,
            long tick, out string duelId);
        bool TryResolve(string duelId, in Incapacitated outcome, long tick, out DuelDecision decision);
        event Action<DuelDecision> Decided;
    }
}
