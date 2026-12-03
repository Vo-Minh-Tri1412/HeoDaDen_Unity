using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>The requesting action owner supplies an execution and target to PhysicalActions.</summary>
    public readonly struct PhysicalActionRequest
    {
        public ActionExecutionId ExecutionId { get; }
        public AgentId Actor { get; }
        public long Execution { get; }
        public PhysicalActionTarget Target { get; }
        public string VerbId { get; }
        public long StartTick { get; }

        public PhysicalActionRequest(AgentId actor, long execution, PhysicalActionTarget target, string verbId,
            long startTick)
        {
            Actor = actor;
            Execution = execution;
            ExecutionId = new ActionExecutionId(new SubjectRef(SubjectKind.Agent, actor.Value, 0), execution);
            Target = target;
            VerbId = verbId;
            StartTick = startTick;
        }

        public PhysicalActionRequest(ActionExecutionId executionId, PhysicalActionTarget target, string verbId, long startTick)
        {
            if (executionId.Driver.Kind != SubjectKind.Agent)
                throw new System.ArgumentException("Physical actions require an Agent driver.", nameof(executionId));

            ExecutionId = executionId;
            Actor = new AgentId(executionId.Driver.InstanceId);
            Execution = executionId.Number;
            Target = target;
            VerbId = verbId;
            StartTick = startTick;
        }
    }
}
