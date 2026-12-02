using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public interface IAgentAttention
    {
        bool TryGetAttention(AgentId observer, AgentId actor, long tick, out AgentAttention attention);
        void CollectObservers(AgentId actor, long tick, List<AgentAttention> destination);
    }
}
