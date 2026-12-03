using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.TitanMission.Runtime.CompanionConfrontation
{
    public interface IConfrontationWorld
    {
        // Validates attempt, observer incarnation, placement commit, player agency and knowledge of the release.
        bool IsQualifiedMercy(string attempt, in AgentEvidence identification, in PhysicalActionOutcome release);
        bool KnowsMercy(in SubjectRef companion, string incidentId, string observationId, string releaseId,
            string knownEvidenceId, long tick);
        bool CanMeet(in SubjectRef player, in SubjectRef companion, string meetingFactId, long tick);
        bool IsDuelEffect(string duelId, in Incapacitated outcome);
        bool IsEggTerminal(long tick);
        int ReadAffinity(AgentId companion, AgentId player);
    }
}
