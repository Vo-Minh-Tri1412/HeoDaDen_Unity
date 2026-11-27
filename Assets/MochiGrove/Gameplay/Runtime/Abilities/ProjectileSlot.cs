using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Trajectory;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Abilities
{
    internal sealed class ProjectileSlot
    {
        internal ProjectileState State;
        internal long Generation;
        internal GameObject View;
        internal GameObject Prefab;
        internal TrailRenderer[] Trails;
        internal ParticleSystem[] Particles;
        internal ProjectileRequest Request;
        internal TrajectorySweep Sweep;
        internal int Ticks;
        internal IProjectileObserver Observer;
        internal readonly HitResolver Resolver = new HitResolver();
    }
}
