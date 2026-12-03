using MochiGrove.Gameplay.Runtime.Actions;

namespace MochiGrove.Gameplay.Runtime.Contracts.Actions
{
    /// <summary>The session action gate owns participation leases for PhysicalActions, MountTravel, melee, and casting.</summary>
    public interface IActionParticipation
    {
        bool TryAcquire(in ActionExecutionId execution, ActionKind kind, SubjectRef? partner);
        bool Owns(in ActionExecutionId execution);
        bool Release(in ActionExecutionId execution);
    }
}
