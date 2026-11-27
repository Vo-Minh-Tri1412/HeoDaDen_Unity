using System;
using MochiGrove.Gameplay.Runtime.Trajectory;

namespace MochiGrove.Gameplay.Runtime.Abilities
{
    public interface IProjectileObserver : IPathSegmentObserver, IDisposable
    {
        bool Activate();
        void End(ProjectileEndReason reason);
    }
}
