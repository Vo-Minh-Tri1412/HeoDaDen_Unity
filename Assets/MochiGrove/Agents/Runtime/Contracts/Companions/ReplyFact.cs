namespace MochiGrove.Agents.Runtime.Contracts.Companions
{
    /// <summary>Companion commits the reply for the local Interaction adapter and its participants.</summary>
    public readonly struct ReplyFact
    {
        public readonly CompanionRequest Request;
        public readonly Answer Answer;
        public readonly string ReasonId;
        public readonly CompanionRequest? Alternative;
        public readonly long Tick;
        public ReplyFact(CompanionRequest request, Answer answer, string reasonId,
            CompanionRequest? alternative, long tick)
        {
            Request = request; Answer = answer; ReasonId = reasonId; Alternative = alternative; Tick = tick;
        }
    }
}
