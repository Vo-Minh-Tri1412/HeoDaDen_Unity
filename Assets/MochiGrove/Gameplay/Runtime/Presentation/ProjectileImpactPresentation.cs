using System;
using MochiGrove.Gameplay.Runtime.Trajectory;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Presentation
{
    // Actor-owned presentation only. Collision and damage remain owned by the launcher/resolver.
    public sealed class ProjectileImpactPresentation : MonoBehaviour
    {
        [SerializeField] private ParticleSystem particles;
        [SerializeField, Min(1)] private int particlesPerImpact = 32;
        [SerializeField, Min(0)] private float surfaceOffset = 0.04f;
        public int ActiveParticles => particles != null ? particles.particleCount : 0;
        public void Initialize()
        {
            if (particles == null || particlesPerImpact < 1 || !float.IsFinite(surfaceOffset) || surfaceOffset < 0)
                throw new InvalidOperationException("Projectile impact presentation requires an authored emitter/count/offset.");
            if (particles.main.simulationSpace != ParticleSystemSimulationSpace.World)
                throw new InvalidOperationException("Impact particles must use world simulation space.");
            Clear();
        }
        public void Play(ProjectileImpact impact)
        {
            if (!isActiveAndEnabled) return;
            particles.transform.position = impact.Point + impact.Normal * surfaceOffset;
            if (!particles.isPlaying) particles.Play(true);
            var burst = new ParticleSystem.EmitParams { position = impact.Point + impact.Normal * surfaceOffset };
            particles.Emit(burst, particlesPerImpact);
        }
        public void Clear() { if (particles != null) particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
        private void OnDisable() => Clear();
    }
}
