using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Claims;

namespace MochiGrove.TitanMission.Runtime.Betrayal
{
    public interface ISecretDealWorld
    {
        bool IsEncounter(AgentId beneficiary, AgentId offerer, string factId, long tick);
        bool MeetsCondition(AgentId beneficiary, string conditionId, long tick);

        // Confirm the evidence refers to an authentic committed fact or trace relevant to this deal.
        bool QualifiesProof(string dealId, AgentId beneficiary, in ReceivedClaimEvidence proof);

        // Deliver this evidence to the offerer under transactionId. A retry may confirm the same committed delivery.
        bool TryCommitHandover(string transactionId, AgentId beneficiary, AgentId offerer, string encounterFactId,
            IReadOnlyList<ReceivedClaimEvidence> proofs, long tick);

        // Commit the reward exactly once by transactionId and return true for an already committed transaction.
        bool TryCommitReward(string transactionId, AgentId beneficiary, in DealReward reward, long tick);
    }
}
