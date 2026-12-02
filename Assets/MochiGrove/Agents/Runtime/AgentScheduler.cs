using System;
using MochiGrove.Gameplay.Runtime.Timing;
using Unity.Profiling;

namespace MochiGrove.Agents.Runtime
{
    public static class AgentScheduler
    {
        private static readonly ProfilerMarker Schedule = new("MochiGrove.Agents.Schedule");

        public static AgentUpdate Poll(SimulationClock clock, AgentRecord agent, AgentScheduleProfile profile, AgentDetail detail) =>
            Poll(clock.Tick, agent, profile, detail);

        public static AgentUpdate Poll(long now, AgentRecord agent, AgentScheduleProfile profile, AgentDetail detail)
        {
            using var _ = Schedule.Auto();
            var cadence = profile.For(detail);
            bool changed = detail != agent.detail;
            agent.detail = detail;
            var due = AgentUpdate.None;
            if (PollDeadline(now, agent.Id, cadence.scanTicks, changed, ref agent.nextScanTick)) due |= AgentUpdate.Scan;
            if (PollDeadline(now, agent.Id, cadence.evaluateTicks, changed, ref agent.nextEvaluateTick)) due |= AgentUpdate.Evaluate;
            return due;
        }

        public static void Wake(SimulationClock clock, AgentRecord agent, AgentUpdate phases)
        {
            if ((phases & AgentUpdate.Scan) != 0) agent.nextScanTick = clock.Tick;
            if ((phases & AgentUpdate.Evaluate) != 0) agent.nextEvaluateTick = clock.Tick;
        }

        private static bool PollDeadline(long now, AgentId id, int interval, bool detailChanged, ref long deadline)
        {
            if (interval <= 0) { deadline = -1; return false; }
            if (deadline < 0) deadline = now + PhaseOffset(id, interval);
            else if (detailChanged) deadline = Math.Min(deadline, now + interval);
            if (now < deadline) return false;
            deadline += ((now - deadline) / interval + 1) * interval;
            return true;
        }

        private static long PhaseOffset(AgentId id, int interval)
        {
            // A fixed ordinal hash keeps staggering consistent across sessions and processes.
            uint hash = 2166136261;
            foreach (char character in id.Value)
                hash = unchecked((hash ^ character) * 16777619);
            return hash % (uint)interval;
        }
    }
}
