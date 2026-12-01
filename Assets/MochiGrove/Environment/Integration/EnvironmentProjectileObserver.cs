using System;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Trajectory;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    internal sealed class EnvironmentProjectileObserver : IProjectileObserver
    {
        private EnvironmentProjectileObserverFactory owner;
        private readonly IWorldInfluence[] effects;
        private readonly float speed;
        private bool activated;
        public bool IsActive
        {
            get
            {
                if (!activated || owner == null) return false;
                foreach (var effect in effects) if (effect?.IsActive == true) return true;
                return false;
            }
        }

        internal EnvironmentProjectileObserver(EnvironmentProjectileObserverFactory factory, IWorldInfluence[] effects,
            float metresPerSecond)
        {
            owner = factory;
            this.effects = effects;
            speed = metresPerSecond;
        }

        public bool Activate()
        {
            if (owner == null) return false;
            foreach (var effect in effects) if (!effect.IsActive) return false;
            return activated = owner != null;
        }
        public void Traversed(Vector3 from, Vector3 to, float metres)
        {
            if (!activated || metres <= 0) return;
            double seconds = metres / (double)speed;
            for (int i = 0; i < effects.Length; i++)
            {
                if (owner == null) return;
                var effect = effects[i];
                if (effect?.IsActive != true) continue;
                try
                {
                    if (effect.Apply(from, to, seconds)) continue;
                }
                catch (Exception error) { Debug.LogException(error); }
                if (owner == null) return;
                effects[i] = null;
                owner.ReportFailure();
                StopEffect(effect);
            }
            if (!IsActive) Dispose();
        }
        public void Impact(ProjectileImpact impact, Vector3 projectileCenter)
        {
            if (!activated) return;
            foreach (var effect in effects)
            {
                if (owner == null) return;
                if (effect?.IsActive != true) continue;
                try
                {
                    if (!effect.Contact(impact.Collider, impact.Point, impact.Normal, projectileCenter))
                        owner?.ReportFailure();
                }
                catch (Exception error)
                {
                    owner?.ReportFailure();
                    Debug.LogException(error);
                }
            }
        }

        public void End(ProjectileEndReason reason) => Dispose();
        public void Dispose()
        {
            var previous = owner;
            owner = null;
            activated = false;
            if (previous == null) return;
            previous.Release(this);
            DisposeEffects(effects);
        }

        internal static void DisposeEffects(IWorldInfluence[] effects)
        {
            foreach (var effect in effects)
            {
                StopEffect(effect);
            }
        }

        private static void StopEffect(IWorldInfluence effect)
        {
            try { effect?.Dispose(); }
            catch (Exception error) { Debug.LogException(error); }
        }
    }
}
