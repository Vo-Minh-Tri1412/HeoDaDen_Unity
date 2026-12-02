using System;
using System.Collections.Generic;
using System.Linq;

namespace MochiGrove.Agents.Runtime
{
    public sealed partial class AgentRoutine
    {
        public RoutineSnapshot CaptureSnapshot()
        {
            var progress = actors.OrderBy(entry => entry.Key.Value, StringComparer.Ordinal).Select(entry =>
            {
                var state = entry.Value;
                RoutineActivity? activity = TryGetActivity(entry.Key, out var current) ? current : null;
                return new RoutineProgress(entry.Key, state.Schedule.Id, state.LastTime, activity,
                    state.WaypointIndex, state.DwellRemaining, state.DwellStartedTick, state.InterruptionId, state.ResumePending);
            });
            var reports = checkIns.Capture().OrderBy(entry => entry.CheckIn.DueTick)
                .ThenBy(entry => entry.CheckIn.CheckInId, StringComparer.Ordinal);
            var learned = knowledge.Values.OrderBy(entry => entry.Learner.Value, StringComparer.Ordinal)
                .ThenBy(entry => entry.Subject.Value, StringComparer.Ordinal)
                .ThenBy(entry => entry.RoutineId, StringComparer.Ordinal)
                .ThenBy(entry => entry.BlockId, StringComparer.Ordinal);
            return new RoutineSnapshot(RoutineSnapshot.CurrentVersion, progress, reports, learned);
        }

        // Bind the authored definitions first, then restore before stepping or sending new orders.
        public bool TryRestore(RoutineSnapshot snapshot)
        {
            if (snapshot == null || snapshot.Version != RoutineSnapshot.CurrentVersion || knowledge.Count != 0 ||
                checkIns.HasRecords || actors.Values.Any(state => state.LastTime.HasValue || state.IsInterrupted))
                return false;

            var restoredActors = new Dictionary<AgentId, RoutineActor>(actors);
            var seenActors = new HashSet<AgentId>();
            foreach (var progress in snapshot.Progress)
            {
                if (!actors.TryGetValue(progress.Actor, out var state) || !seenActors.Add(progress.Actor) ||
                    !TryRestoreActor(progress, state.Schedule, out var restored))
                    return false;
                restoredActors[progress.Actor] = restored;
            }

            var restoredCheckIns = new RoutineCheckIns();
            foreach (var record in snapshot.CheckIns)
            {
                if (!restoredActors.TryGetValue(record.CheckIn.Actor, out var state) ||
                    !ValidCheckIn(record, state) || !restoredCheckIns.TryRestore(record))
                    return false;
            }
            foreach (var entry in restoredActors)
            {
                var state = entry.Value;
                if (state.Block.Id != null && state.Schedule.TryGetAssignment(state.Block.Id, out _) &&
                    !restoredCheckIns.HasOccurrence(entry.Key, state))
                    return false;
            }

            var restoredKnowledge = new Dictionary<(AgentId, AgentId, string, string), LearnedRoutine>();
            foreach (var learning in snapshot.Knowledge)
                if (!IsValidLearning(learning) || !restoredKnowledge.TryAdd(LearningKey(learning), learning))
                    return false;

            actors = restoredActors;
            checkIns = restoredCheckIns;
            knowledge = restoredKnowledge;
            return true;
        }

        private static bool TryRestoreActor(in RoutineProgress progress, RoutineSchedule schedule, out RoutineActor state)
        {
            state = null;
            var interruption = progress.InterruptionId;
            if (progress.RoutineId != schedule.Id || (interruption != null &&
                (!RoutineSchedule.IsId(interruption) || progress.ResumePending)))
                return false;

            var block = default(RoutineTimeBlock);
            long startsOnWorldDay = 0;
            if (progress.LastTime is RoutineTime time)
            {
                if (!RoutineSchedule.IsTime(time)) return false;
                block = schedule.At(time, out startsOnWorldDay);
            }
            bool interrupted = interruption != null || progress.ResumePending;
            long startedTick = 0;
            if (progress.Activity is RoutineActivity activity)
            {
                if (block.Id == null || activity.RoutineId != schedule.Id || activity.BlockId != block.Id ||
                    activity.ActivityId != block.ActivityId || activity.StartsOnWorldDay != startsOnWorldDay ||
                    activity.IsInterrupted != interrupted || activity.StartedTick < 0 || activity.StartedTick > progress.LastTime.Value.Tick)
                    return false;
                startedTick = activity.StartedTick;
            }
            else if (block.Id != null) return false;

            if (!ValidCursor(progress, block, startedTick, interrupted)) return false;
            state = new RoutineActor(schedule)
            {
                Block = block,
                StartsOnWorldDay = startsOnWorldDay,
                StartedTick = startedTick,
                LastTime = progress.LastTime,
                WaypointIndex = progress.WaypointIndex,
                DwellRemaining = progress.DwellRemaining,
                DwellStartedTick = progress.DwellStartedTick,
                InterruptionId = interruption,
                ResumePending = progress.ResumePending
            };
            return true;
        }

        private static bool ValidCursor(in RoutineProgress progress, in RoutineTimeBlock block, long startedTick, bool interrupted)
        {
            var route = block.Route;
            int count = route == null ? (block.Id == null || interrupted ? 0 : 1) : route.Waypoints.Count;
            int index = progress.WaypointIndex;
            int remaining = progress.DwellRemaining;
            if (index < 0 || index > count || (route != null && route.Loop && index == count) || remaining < 0)
                return false;
            if (remaining == 0) return !progress.DwellStartedTick.HasValue;
            if (route == null || index == count || remaining > route.Waypoints[index].DwellTicks) return false;
            return !progress.DwellStartedTick.HasValue || (!interrupted && progress.DwellStartedTick.Value >= startedTick &&
                progress.DwellStartedTick.Value <= progress.LastTime.Value.Tick &&
                progress.LastTime.Value.Tick - progress.DwellStartedTick.Value < remaining);
        }

        private static bool ValidCheckIn(in RoutineCheckInRecord record, RoutineActor state)
        {
            var fact = record.CheckIn;
            if (fact.RoutineId != state.Schedule.Id || !RoutineSchedule.IsId(fact.BlockId) ||
                !state.Schedule.TryGetAssignment(fact.BlockId, out var assignment) ||
                !record.Receiver.Equals(assignment.Receiver) || fact.UnitId != assignment.UnitId || fact.NodeId != assignment.NodeId ||
                !RoutineSchedule.IsWorldPoint(fact.AssignedArea) || record.OpenedTick < 0 || !state.LastTime.HasValue ||
                record.OpenedTick > state.LastTime.Value.Tick ||
                fact.DueTick != RoutineCheckIns.DueTick(record.OpenedTick, state.Schedule.FindBlock(fact.BlockId).CheckInDeadlineOffsetTicks) ||
                fact.CheckInId != RoutineCheckIns.OccurrenceId(fact.Actor, fact.RoutineId, fact.BlockId, record.StartsOnWorldDay))
                return false;

            if (record.ReceivedTick is long received)
                return RoutineSchedule.IsId(record.DeliveryId) && fact.MissedTick == -1 &&
                    received >= record.OpenedTick && received <= fact.DueTick;
            return record.DeliveryId == null && (fact.MissedTick == -1 ||
                (fact.DueTick < long.MaxValue && fact.MissedTick == fact.DueTick + 1));
        }
    }
}
