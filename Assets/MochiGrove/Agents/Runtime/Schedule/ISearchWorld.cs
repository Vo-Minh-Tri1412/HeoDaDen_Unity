using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public interface ISearchWorld
    {
        bool HasEvidence(AgentId actor, in AgentEvidence evidence, long tick);
        bool HasOrder(AgentId actor, in SearchOrder order, long tick);

        // A claimed actor must still be eligible to continue. The post can change at a watch handoff.
        bool TryReadSearcher(AgentId actor, long tick, out string postId);

        // Includes SD1 searchers assigned from this post. Schedule deducts their active claims.
        int CountPostStaff(string postId, long tick);
        bool CollectSites(in AgentWorldPoint center, float radius, long tick, List<SearchSite> destination);
        bool TryReadTravel(AgentId actor, in SearchSite site, long tick, out float seconds);
        SearchInspection Inspect(AgentId actor, in SearchSite site, long tick);
    }
}
