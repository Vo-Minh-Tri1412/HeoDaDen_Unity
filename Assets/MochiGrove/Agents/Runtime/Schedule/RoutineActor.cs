using System;

namespace MochiGrove.Agents.Runtime
{
    internal sealed class RoutineActor
    {
        internal readonly RoutineSchedule Schedule;
        internal RoutineTimeBlock Block;
        internal long StartsOnWorldDay;
        internal long StartedTick;
        internal RoutineTime? LastTime;
        internal string InterruptionId;
        internal bool ResumePending;
        internal int WaypointIndex;
        // Measured from DwellStartedTick, or frozen while the actor returns to the waypoint.
        internal int DwellRemaining;
        internal long? DwellStartedTick;

        internal RoutineActor(RoutineSchedule schedule) => Schedule = schedule;

        internal bool IsInterrupted => InterruptionId != null || ResumePending;

        internal void ChangeBlock(in RoutineTimeBlock block, long startsOnWorldDay, long tick)
        {
            Block = block;
            StartsOnWorldDay = startsOnWorldDay;
            StartedTick = tick;
            WaypointIndex = 0;
            DwellRemaining = 0;
            DwellStartedTick = null;
        }

        internal void PauseProgress()
        {
            if (DwellStartedTick.HasValue)
            {
                DwellRemaining = (int)Math.Max(0, DwellRemaining - (LastTime.Value.Tick - DwellStartedTick.Value));
                DwellStartedTick = null;
            }

            // Returning to a stationary activity requires a fresh arrival after an interruption.
            if (Block.Route == null) WaypointIndex = 0;
        }

        internal void Travel(AgentId actor, IRoutineWorld world, long tick)
        {
            var route = Block.Route;
            if (route == null)
            {
                if (WaypointIndex == 0 && TryArrive(actor, world, Block.SiteId, tick)) WaypointIndex = 1;
                return;
            }

            if (DwellStartedTick.HasValue)
            {
                if (tick - DwellStartedTick.Value < DwellRemaining) return;
                AdvanceWaypoint(route);
            }

            if (WaypointIndex == route.Waypoints.Count) return;
            var waypoint = route.Waypoints[WaypointIndex];
            if (!TryArrive(actor, world, waypoint.SiteId, tick)) return;
            if (waypoint.OverrideLook) world.Look(actor, waypoint.LookDirection);
            if (DwellRemaining == 0) DwellRemaining = waypoint.DwellTicks;

            if (DwellRemaining == 0) AdvanceWaypoint(route);
            else DwellStartedTick = tick;
        }

        private void AdvanceWaypoint(RoutineRoute route)
        {
            WaypointIndex++;
            if (route.Loop && WaypointIndex == route.Waypoints.Count) WaypointIndex = 0;
            DwellRemaining = 0;
            DwellStartedTick = null;
        }

        private static bool TryArrive(AgentId actor, IRoutineWorld world, string siteId, long tick)
        {
            if (!world.TryResolveSite(siteId, out var destination) || !RoutineSchedule.IsWorldPoint(destination))
            {
                world.StopTravel(actor);
                return false;
            }

            var status = world.TravelTo(actor, destination, tick);
            if (status != RoutineTravelStatus.Moving) world.StopTravel(actor);
            return status == RoutineTravelStatus.Arrived;
        }
    }
}
