using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Companions;
using MochiGrove.Agents.Runtime.Contracts.Companions;

namespace MochiGrove.Agents.Tests.EditMode.Companions
{
    internal sealed class CompanionTestWorld : ICompanionExecutionWorld
    {
        public readonly Dictionary<string, PlanReading> Readings = new();
        public readonly List<string> Commits = new();
        public readonly List<long> Canceled = new();
        public readonly HashSet<string> QualifiedChoices = new();
        public readonly HashSet<long> OwnerCommitted = new();
        public bool Work = true;
        public bool Reads = true;
        public StepResult Advance = StepResult.Committed;
        public StepResult Withdraw = StepResult.Waiting;
        public long LastExecution, RoutineTick = -1;

        public bool TryRead(in CompanionRequest candidate, long tick, out PlanReading reading)
        {
            if (Reads && Readings.TryGetValue(candidate.PlanId, out reading))
                return true;
            reading = default;
            return false;
        }

        public bool HasEvidence(in KnownChoice choice) => QualifiedChoices.Contains(choice.EvidenceId);
        public bool HasCommittedStep(in CompanionRequest request, string stepId, long execution, long tick) =>
            OwnerCommitted.Contains(execution);
        public bool CanWork(AgentId companion, long tick) => Work;
        public void CancelUncommitted(in CompanionRequest request, long execution, long tick) => Canceled.Add(execution);
        public StepResult TryWithdraw(in CompanionRequest request, long execution, long tick) => Withdraw;
        public void ResumeRoutine(AgentId companion, long tick) => RoutineTick = tick;

        public StepResult TryAdvance(in CompanionRequest accepted, string stepId, long execution,
            long tick, out string reasonId)
        {
            reasonId = null;
            LastExecution = execution;
            if (Advance == StepResult.Committed)
            {
                OwnerCommitted.Add(execution);
                Commits.Add(stepId);
            }
            return Advance;
        }
    }
}
