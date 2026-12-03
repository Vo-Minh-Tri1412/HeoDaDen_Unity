using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Contracts.Movement
{
    /// <summary>The fixed-tick motor owns locomotion and contact reads consumed by animation, Information, and audio.</summary>
    public interface ILocomotionRead
    {
        bool TryRead(in SubjectRef subject, long tick, out LocomotionRead reading);
        event Action<GroundContact> GroundContactCommitted;
    }
}
