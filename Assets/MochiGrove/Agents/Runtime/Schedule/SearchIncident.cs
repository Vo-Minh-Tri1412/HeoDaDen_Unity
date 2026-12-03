using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    internal sealed class SearchIncident
    {
        internal string Id { get; }
        internal long OpenedTick { get; }
        internal long ExpiresTick { get; }
        internal Dictionary<AgentId, SearchFocus> Interested { get; } = new();
        internal Dictionary<string, SearchSiteResult> Checked { get; } = new(StringComparer.Ordinal);

        internal SearchIncident(string id, long openedTick, long expiresTick) =>
            (Id, OpenedTick, ExpiresTick) = (id, openedTick, expiresTick);
    }
}
