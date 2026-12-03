using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.TitanMission.Runtime.Betrayal;

namespace MochiGrove.TitanMission.Runtime.CompanionConfrontation
{
    public interface IConfrontationWorld
    {
        bool HasAcceptedDeal(string attemptId, string dealId, AgentId beneficiary, long tick);
        bool CanMeet(in SubjectRef player, in SubjectRef companion, string meetingFactId, long tick);
        bool IsDuelEffect(string duelId, in Incapacitated outcome);
        // Accept only the matching committed death, dialogue, or departure fact for this downed participant.
        bool IsDownedResolution(string duelId, in SubjectRef player, in SubjectRef companion,
            DownedCompanionOutcome outcome, string factId, long tick);
        bool IsEggTerminal(long tick);
        int ReadAffinity(AgentId companion, AgentId player);
    }
}
