using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct SearchIncidentSnapshot
    {
        public readonly string Id;
        public readonly long OpenedTick, ExpiresTick;
        public readonly IReadOnlyList<(AgentId Actor, SearchFocus Focus)> Interested;
        public readonly IReadOnlyList<SearchSiteResult> Checked;

        public SearchIncidentSnapshot(string id, long openedTick, long expiresTick,
            IReadOnlyList<(AgentId Actor, SearchFocus Focus)> interested, IReadOnlyList<SearchSiteResult> checkedSites)
        {
            (Id, OpenedTick, ExpiresTick) = (id, openedTick, expiresTick);
            Interested = AppraisalReadings.Copy(interested);
            Checked = AppraisalReadings.Copy(checkedSites);
        }
    }
}
