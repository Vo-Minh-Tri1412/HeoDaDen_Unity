using System;
using MochiGrove.Gameplay.Runtime.Trajectory;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Abilities
{
    public interface IProjectileObserver : IPathSegmentObserver, IDisposable
    {
        bool Activate();
        void Impact(ProjectileImpact impact, Vector3 projectileCenter) { }
        void End(ProjectileEndReason reason);
    }
}
