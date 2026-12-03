using MochiGrove.Agents.Runtime.Contracts.Companions;

namespace MochiGrove.Agents.Runtime.Companions
{
    public interface ICompanionExecutionWorld : ICompanionWorld
    {
        bool CanWork(AgentId companion, long tick);
        bool TryLocateAlternative(in CompanionRequest requested, CompanionPlan plan, long tick,
            out AgentWorldPoint goal, out AgentWorldPoint rendezvous)
        {
            goal = requested.Goal;
            rendezvous = requested.Rendezvous;
            return true;
        }
        bool HasCommittedStep(in CompanionRequest request, string stepId, long execution, long tick) => false;
        void CancelUncommitted(in CompanionRequest request, long execution, long tick);
        StepResult TryWithdraw(in CompanionRequest request, long execution, long tick);
        void ResumeRoutine(AgentId companion, long tick);
    }
}
