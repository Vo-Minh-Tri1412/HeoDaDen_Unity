using System.Collections.Generic;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.Agents.Tests.EditMode.Schedule
{
    internal sealed class SearchRoutineTestWorld : ISearchWorld
    {
        internal readonly List<SearchSite> Sites = new();
        internal readonly HashSet<AgentId> Informed = new();
        internal readonly HashSet<AgentId> Available = new();
        internal readonly HashSet<string> BlockedSites = new();
        internal readonly Dictionary<AgentId, float> TravelSeconds = new();
        internal string PostId = "post";
        internal int PostStaff = 2;
        internal bool Ready = true;
        internal SearchInspection Inspection = SearchInspection.Empty;

        public bool HasEvidence(AgentId actor, in AgentEvidence evidence, long tick) =>
            Informed.Contains(actor);

        public bool HasOrder(AgentId actor, in SearchOrder order, long tick) => Informed.Contains(actor);

        public bool TryReadSearcher(AgentId actor, long tick, out string postId)
        {
            postId = PostId;
            return Available.Contains(actor);
        }

        public int CountPostStaff(string postId, long tick) => PostStaff;

        public bool CollectSites(in AgentWorldPoint center, float radius, long tick, List<SearchSite> destination)
        {
            if (Ready) destination.AddRange(Sites);
            return Ready;
        }

        public bool TryReadTravel(AgentId actor, in SearchSite site, long tick, out float seconds)
        {
            if (!TravelSeconds.TryGetValue(actor, out seconds)) seconds = 1;
            return !BlockedSites.Contains(site.SiteId);
        }

        public SearchInspection Inspect(AgentId actor, in SearchSite site, long tick) => Inspection;
    }
}
