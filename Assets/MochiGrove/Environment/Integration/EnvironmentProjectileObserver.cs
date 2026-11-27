using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Abilities;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    internal sealed class EnvironmentProjectileObserver : IProjectileObserver
    {
        private EnvironmentProjectileObserverFactory owner;
        private readonly IThermalInfluence influence;
        private readonly float speed;
        private bool activated;
        public bool IsActive => activated && owner != null && influence.IsActive;
        internal EnvironmentProjectileObserver(EnvironmentProjectileObserverFactory factory, IThermalInfluence source, float metresPerSecond)
        { owner = factory; influence = source; speed = metresPerSecond; }
        public bool Activate() { activated = owner != null && influence.IsActive; return activated; }
        public void Traversed(Vector3 from, Vector3 to, float metres)
        {
            if (!IsActive || metres <= 0) return;
            var result = influence.Apply(new SweptInfluenceInterval(from, to, metres / (double)speed));
            if (result != ThermalFailure.None) { owner.ReportFailure(result); Dispose(); }
        }
        public void End(ProjectileEndReason reason) => Dispose();
        public void Dispose()
        {
            var previous = owner; owner = null; activated = false;
            if (previous != null) { influence.Dispose(); previous.Release(this); }
        }
    }
}
