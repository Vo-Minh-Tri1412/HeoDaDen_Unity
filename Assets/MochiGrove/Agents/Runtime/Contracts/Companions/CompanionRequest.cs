namespace MochiGrove.Agents.Runtime.Contracts.Companions
{
    /// <summary>The local Interaction requester supplies a revisioned proposal to Companion.</summary>
    public readonly struct CompanionRequest
    {
        public readonly AgentId Sender, Recipient;
        public readonly string RequestId, JobId, PlanId, TargetInstanceId;
        public readonly int Revision, Quantity;
        public readonly AgentWorldPoint Goal, Rendezvous;
        public readonly long ExpiresTick;
        public CompanionRequest(AgentId sender, AgentId recipient, string requestId, string jobId,
            string planId, string targetInstanceId, int revision, int quantity, AgentWorldPoint goal,
            AgentWorldPoint rendezvous, long expiresTick)
        {
            Sender = sender; Recipient = recipient; RequestId = requestId; JobId = jobId;
            PlanId = planId; TargetInstanceId = targetInstanceId; Revision = revision;
            Quantity = quantity; Goal = goal; Rendezvous = rendezvous; ExpiresTick = expiresTick;
        }
    }
}
