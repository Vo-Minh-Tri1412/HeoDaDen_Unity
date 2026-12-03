using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>PhysicalActions owns verb progression, living holds, and wake for action adapters and MissionFlow.</summary>
    public interface IPhysicalActions
    {
        event Action<PhysicalActionOutcome> Committed;
        bool TryStart(in PhysicalActionRequest request);
        bool TryRelease(AgentId actor, long execution, long tick);
        bool TryCancel(AgentId actor, long execution, long tick);
        void Step(AgentId actor, long tick);

        /// <summary>Legacy cohorts reject the incarnation-aware end operation until their writer is enrolled.</summary>
        PhysicalReleaseResult TryEnd(in ActionExecutionId execution, PhysicalReleaseCause cause, long tick) =>
            PhysicalReleaseResult.Rejected;

        /// <summary>Available on writers that commit incarnation-aware living incapacitation.</summary>
        event Action<Incapacitated> IncapacitationCommitted
        {
            add => throw new NotSupportedException("The legacy PhysicalActions writer has no incapacitation feed.");
            remove { }
        }
    }
}
