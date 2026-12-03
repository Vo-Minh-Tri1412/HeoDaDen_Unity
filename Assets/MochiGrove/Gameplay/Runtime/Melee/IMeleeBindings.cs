using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    /// <summary>Owner-neutral inputs and swept motion supplementing the fixed C07 world queries.</summary>
    public interface IMeleeBindings
    {
        // Revision changes when a committed effect invalidates previously collected contact geometry.
        long GeometryRevision { get; }
        bool TryReadPose(in SubjectRef actor, long revision, out MeleePose pose);
        // Return the same reviewed track instance while the binding is valid for the live execution.
        bool TryBindMove(in SubjectRef actor, long revision, MeleeMove move, out MeleeTrack track, out float damageBonus);
        bool TryBindGuard(in SubjectRef actor, long revision, MeleeGuardProfile guard);
        bool TryReadPartRules(in SubjectRef actor, long revision, string partId, out MeleePartRules rules);
        bool TryReadReleaseSource(in LandingRead landing, out string regionId, out Vector3 position);
        // Apply delta through the authoritative motor. No animation sampling or teleport.
        bool TryMove(in SubjectRef actor, in ActionExecutionId execution, Vector3 localDelta, float yaw, float stepX, float stepZ);
        void EndHoldForExhaustion(in SubjectRef actor, long tick);
    }
}
