namespace MochiGrove.Agents.Runtime
{
    public interface IAgentAppraisal : IAgentAttention
    {
        AppraisalDecision Evaluate(AgentId perceivedActor, AgentWorldPoint observerPosition,
            in AgentPerceptionSample perception, in AppraisalContext context, AppraisalProfile profile, string currentIntentId);
        void EndPerception(AgentId observer, string trackId, long tick);
    }
}
