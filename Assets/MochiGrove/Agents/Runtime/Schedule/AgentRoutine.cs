using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>Session-owned schedules driven by the host's clock and world readings.</summary>
    public sealed partial class AgentRoutine : IAgentRoutine
    {
        private readonly IRoutineWorld world;
        private Dictionary<AgentId, RoutineActor> actors = new();
        private RoutineCheckIns checkIns = new();
        private Dictionary<(AgentId Learner, AgentId Subject, string Routine, string Block), LearnedRoutine> knowledge = new();

        public event Action<RoutineCheckIn> CheckInOpened;
        public event Action<RoutineCheckIn> CheckInMissed;
        public event Action<LearnedRoutine> RoutineLearned;

        public AgentRoutine(IRoutineWorld world) => this.world = world ?? throw new ArgumentNullException(nameof(world));

        public bool TryBind(AgentId actor, AgentRoutineDefinition definition, out string error,
            IReadOnlyDictionary<string, RoutineCheckInAssignment> assignments = null)
        {
            if (!actor.IsValid || actors.ContainsKey(actor))
            {
                error = "A routine needs a valid actor ID without an existing binding.";
                return false;
            }

            try
            {
                actors.Add(actor, new RoutineActor(new RoutineSchedule(definition, assignments)));
                error = null;
                return true;
            }
            catch (ArgumentException exception)
            {
                error = exception.Message;
                return false;
            }
        }

        public bool TryGetActivity(AgentId actor, out RoutineActivity activity)
        {
            if (actors.TryGetValue(actor, out var state) && state.Block.Id != null)
            {
                activity = new RoutineActivity(state.Schedule.Id, state.Block.Id, state.Block.ActivityId,
                    state.StartsOnWorldDay, state.StartedTick, state.IsInterrupted);
                return true;
            }

            activity = default;
            return false;
        }

        // Supply each relevant block boundary and subsequent world reading during catch-up.
        public void Step(AgentId actor, in RoutineTime time)
        {
            if (!actors.TryGetValue(actor, out var state) || !RoutineSchedule.IsTime(time) ||
                (state.LastTime is RoutineTime previous && (time.Tick <= previous.Tick || time.WorldDay < previous.WorldDay ||
                    (time.WorldDay == previous.WorldDay && time.WorldHour < previous.WorldHour))))
                return;

            ResolveOverdueCheckIns(time.Tick);
            state.LastTime = time;
            bool wasInterrupted = state.IsInterrupted;
            state.ResumePending = false;
            var block = state.Schedule.At(time, out long startsOnWorldDay);
            if (block.Id != state.Block.Id || (block.Id != null && startsOnWorldDay != state.StartsOnWorldDay))
            {
                if (state.Block.Id != null && !wasInterrupted) world.StopTravel(actor);
                state.ChangeBlock(block, startsOnWorldDay, time.Tick);
                if (block.Id != null && state.Schedule.TryGetAssignment(block.Id, out var assignment) &&
                    checkIns.TryOpen(actor, state, assignment, out var checkIn))
                    CheckInOpened?.Invoke(checkIn);
            }

            if (block.Id != null && !state.IsInterrupted) state.Travel(actor, world, time.Tick);
        }

        public bool TryInterrupt(AgentId actor, string interruptionId)
        {
            if (!RoutineSchedule.IsId(interruptionId) || !actors.TryGetValue(actor, out var state) ||
                state.InterruptionId != null)
                return false;

            bool wasInterrupted = state.IsInterrupted;
            state.PauseProgress();
            state.InterruptionId = interruptionId;
            state.ResumePending = false;
            if (state.Block.Id != null && !wasInterrupted) world.StopTravel(actor);
            return true;
        }

        // Release now and publish the selected activity on the next clock sample.
        public bool TryResume(AgentId actor, string interruptionId)
        {
            if (!RoutineSchedule.IsId(interruptionId) || !actors.TryGetValue(actor, out var state) ||
                state.InterruptionId != interruptionId)
                return false;

            state.InterruptionId = null;
            state.ResumePending = true;
            return true;
        }

        public bool AcknowledgeCheckIn(string checkInId, in ReportReceipt receipt) => checkIns.Acknowledge(checkInId, receipt);

        // Run after delivery has processed receipts through this tick, including with no active actors.
        public void ResolveOverdueCheckIns(long tick)
        {
            while (checkIns.TryMissNext(tick, out var missed)) CheckInMissed?.Invoke(missed);
        }

        // The host authenticates the encounter or source before submitting a learning fact.
        public bool RecordLearning(in LearnedRoutine learning)
        {
            if (!IsValidLearning(learning) || !knowledge.TryAdd(LearningKey(learning), learning))
                return false;

            RoutineLearned?.Invoke(learning);
            return true;
        }

        private bool IsValidLearning(in LearnedRoutine learning) =>
            learning.Learner.IsValid && learning.Source.IsValid && learning.LearnedTick >= 0 &&
            RoutineSchedule.IsId(learning.BlockId) && actors.TryGetValue(learning.Subject, out var subject) &&
            learning.RoutineId == subject.Schedule.Id && subject.Schedule.FindBlock(learning.BlockId).Id != null;

        private static (AgentId, AgentId, string, string) LearningKey(in LearnedRoutine learning) =>
            (learning.Learner, learning.Subject, learning.RoutineId, learning.BlockId);
    }
}
