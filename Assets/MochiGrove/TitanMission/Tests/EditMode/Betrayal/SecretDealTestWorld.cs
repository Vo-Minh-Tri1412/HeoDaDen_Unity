using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Claims;
using MochiGrove.TitanMission.Runtime.Betrayal;

namespace MochiGrove.TitanMission.Tests.EditMode.Betrayal
{
    internal sealed class SecretDealTestWorld : ISecretDealWorld
    {
        internal readonly HashSet<string> Conditions = new();
        internal bool AuthenticProof = true, CanDeliver = true, CanPay = true;
        internal int Handovers, Rewards;
        internal string RewardTransaction;

        public bool IsEncounter(AgentId beneficiary, AgentId offerer, string factId, long tick) => factId == "met";
        public bool MeetsCondition(AgentId beneficiary, string conditionId, long tick) => Conditions.Contains(conditionId);
        public bool QualifiesProof(string dealId, AgentId beneficiary, in ReceivedClaimEvidence proof) => AuthenticProof;

        public bool TryCommitHandover(string transactionId, AgentId beneficiary, AgentId offerer, string encounterFactId,
            IReadOnlyList<ReceivedClaimEvidence> proofs, long tick)
        {
            if (!CanDeliver)
                return false;
            Handovers++;
            return true;
        }

        public bool TryCommitReward(string transactionId, AgentId beneficiary, in DealReward reward, long tick)
        {
            if (!CanPay)
                return false;
            RewardTransaction = transactionId;
            Rewards++;
            return true;
        }
    }
}
