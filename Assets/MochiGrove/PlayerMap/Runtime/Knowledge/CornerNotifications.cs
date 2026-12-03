using System;
using System.Collections.Generic;

namespace MochiGrove.PlayerMap.Runtime.Knowledge
{
    /// <summary>One notification stream per HUD session. The host only routes committed incidents.</summary>
    public sealed class CornerNotifications
    {
        public const string CivilianReportedToGuardsKey = "hud.notice.civilian_reported_to_guards";

        private readonly HashSet<string> routedIncidents = new(StringComparer.Ordinal);
        private readonly List<CornerNotice> active = new();
        private readonly long? restoredThroughTick;

        public CornerNotifications(long? restoredThroughTick = null)
        {
            if (restoredThroughTick < 0) throw new ArgumentOutOfRangeException(nameof(restoredThroughTick));
            this.restoredThroughTick = restoredThroughTick;
        }

        public bool Record(in CornerNotice notice, long tick)
        {
            if (notice.IncidentId == null || notice.CommittedTick > tick ||
                notice.CommittedTick <= restoredThroughTick || tick - notice.CommittedTick >= notice.DurationTicks ||
                !routedIncidents.Add(notice.IncidentId))
                return false;

            active.Add(notice);
            return true;
        }

        public void Collect(long tick, List<CornerNotice> destination)
        {
            active.RemoveAll(notice => tick >= notice.CommittedTick && tick - notice.CommittedTick >= notice.DurationTicks);
            destination.Clear();
            foreach (var notice in active)
                if (notice.CommittedTick <= tick)
                    destination.Add(notice);

            destination.Sort(static (a, b) =>
            {
                int time = a.CommittedTick.CompareTo(b.CommittedTick);
                return time != 0 ? time : string.CompareOrdinal(a.IncidentId, b.IncidentId);
            });
        }
    }
}
