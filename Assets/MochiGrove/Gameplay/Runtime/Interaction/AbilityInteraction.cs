using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Trajectory;
using UnityEngine;
namespace MochiGrove.Gameplay.Runtime.Interaction
{
    // Replace the component to introduce a different input strategy; execution/damage stay unchanged.
    public abstract class AbilityInteraction : MonoBehaviour
    {
        public abstract bool IsCapturing { get; }
        public abstract Vector2 Cursor { get; }
        public abstract float RemainingSeconds { get; }
        public abstract AbilityFailure LastFailure { get; }
        public abstract TrajectoryError LastTrajectoryError { get; }
        public abstract void Bind(AbilityInteractionContext context);
        public abstract void Begin(ProjectileSettings settings, double realtime);
        public virtual AbilityFailure CastAimed(ProjectileSettings settings) => AbilityFailure.InvalidRequest;
        public abstract void Pointer(Vector2 delta);
        public abstract void Release();
        public abstract void Cancel(AbilityFailure reason = AbilityFailure.Cancelled);
        public abstract void AdvanceRealtime(double realtime);
    }
}
