using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>The requesting action owner identifies the target for PhysicalActions and its world adapter.</summary>
    public readonly struct PhysicalActionTarget
    {
        public SubjectRef Subject { get; }
        public AgentId Actor { get; }
        public string BodyId { get; }

        public PhysicalActionTarget(AgentId actor, string bodyId)
        {
            Actor = actor;
            BodyId = bodyId;
            Subject = string.IsNullOrEmpty(bodyId)
                ? new SubjectRef(SubjectKind.Agent, actor.Value, 0)
                : new SubjectRef(SubjectKind.Body, bodyId, 0);
        }

        public PhysicalActionTarget(SubjectRef subject)
        {
            Subject = subject;
            Actor = subject.Kind == SubjectKind.Agent ? new AgentId(subject.InstanceId) : default;
            BodyId = subject.Kind == SubjectKind.Body ? subject.InstanceId : null;
        }
    }
}
