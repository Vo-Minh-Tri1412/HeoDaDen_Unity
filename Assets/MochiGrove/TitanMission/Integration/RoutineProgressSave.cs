using System;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class RoutineProgressSave
    {
        public string actor, routine, block, activity, interruption;
        public long lastTick = -1, lastDay, startDay, startedTick, dwellStarted = -1;
        public float lastHour;
        public int waypoint, dwell;
        public bool resume;

        internal RoutineProgressSave(in RoutineProgress value)
        {
            actor = value.Actor.Value;
            routine = value.RoutineId;
            lastTick = value.LastTime?.Tick ?? -1;
            lastDay = value.LastTime?.WorldDay ?? 0;
            lastHour = value.LastTime?.WorldHour ?? 0;
            block = value.Activity?.BlockId;
            activity = value.Activity?.ActivityId;
            startDay = value.Activity?.StartsOnWorldDay ?? 0;
            startedTick = value.Activity?.StartedTick ?? 0;
            waypoint = value.WaypointIndex;
            dwell = value.DwellRemaining;
            dwellStarted = value.DwellStartedTick ?? -1;
            interruption = value.InterruptionId;
            resume = value.ResumePending;
        }

        internal RoutineProgress ToProgress()
        {
            bool interrupted = !string.IsNullOrEmpty(interruption);
            return new RoutineProgress(new AgentId(actor), routine,
                lastTick < 0 ? null : new RoutineTime(lastTick, lastDay, lastHour),
                string.IsNullOrEmpty(block) ? null : new RoutineActivity(routine, block, activity, startDay, startedTick, interrupted || resume),
                waypoint, dwell, dwellStarted < 0 ? null : dwellStarted, interrupted ? interruption : null, resume);
        }
    }
}
