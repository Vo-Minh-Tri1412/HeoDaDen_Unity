using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Contracts.Movement
{
    /// <summary>The fixed-tick motor publishes supported locomotion for animation and presentation.</summary>
    public readonly struct LocomotionRead
    {
        public readonly SubjectRef Subject;
        public readonly string StanceId, GaitId;
        public readonly Vector3 LocalVelocity;
        public readonly bool Supported;
        public readonly float GaitPhase01;
        public readonly long Tick;
        public LocomotionRead(SubjectRef subject, string stanceId, string gaitId, Vector3 localVelocity,
            bool supported, float gaitPhase01, long tick) =>
            (Subject, StanceId, GaitId, LocalVelocity, Supported, GaitPhase01, Tick) =
            (subject, stanceId, gaitId, localVelocity, supported, gaitPhase01, tick);
    }
}
