using System;

namespace MochiGrove.Agents.Runtime
{
    public interface IAgentRoutine
    {
        event Action<RoutineCheckIn> CheckInOpened;
        event Action<RoutineCheckIn> CheckInMissed;
        event Action<LearnedRoutine> RoutineLearned;
        bool TryGetActivity(AgentId actor, out RoutineActivity activity);
        void Step(AgentId actor, in RoutineTime time);
        bool TryInterrupt(AgentId actor, string interruptionId);
        bool TryResume(AgentId actor, string interruptionId);
        bool AcknowledgeCheckIn(string checkInId, in ReportReceipt receipt);
        bool RecordLearning(in LearnedRoutine learning);
    }
}
