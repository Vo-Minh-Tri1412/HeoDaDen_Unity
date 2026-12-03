using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.PlayerFoundation.Runtime
{
    /// <summary>Magic owns the concealment interval read by Perception and HUD invalidation.</summary>
    public interface IBodySightMask
    {
        bool ConcealsBody(in SubjectRef subject, long tick);
        event Action<SubjectRef, long> Changed;
    }
}
