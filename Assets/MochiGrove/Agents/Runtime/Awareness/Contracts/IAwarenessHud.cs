using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime.Awareness
{
    public interface IAwarenessHud
    {
        void Render(AgentId player, AgentWorldPoint playerPosition, long tick, IReadOnlyList<AgentAttention> observers);
        void ShowHit(in AwarenessHit hit);
        void Clear();
    }
}
