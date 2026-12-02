using System;

namespace MochiGrove.Agents.Runtime
{
    public interface IPhysicalActions
    {
        event Action<PhysicalActionOutcome> Committed;
        bool TryStart(in PhysicalActionRequest request);
        bool TryRelease(AgentId actor, long execution, long tick);
        bool TryCancel(AgentId actor, long execution, long tick);
        void Step(AgentId actor, long tick);
    }
}
