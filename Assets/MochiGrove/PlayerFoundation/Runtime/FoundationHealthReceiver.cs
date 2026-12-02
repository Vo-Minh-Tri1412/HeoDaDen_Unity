using System;
using MochiGrove.Gameplay.Runtime.Actor;
using MochiGrove.Gameplay.Runtime.Damage;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    public sealed class FoundationHealthReceiver : MonoBehaviour, IDamageReceiver
    {
        private FoundationVitals vitals;
        private FoundationProgress progress;
        private GameplayActor actor;
        private Func<float, float, float> mitigate;
        public bool CanReceiveHits => isActiveAndEnabled && vitals != null && vitals.Health > 0;

        public void Bind(FoundationVitals runtimeVitals, FoundationProgress runtimeProgress, Func<float, float, float> mitigation = null)
        {
            vitals = runtimeVitals ?? throw new ArgumentNullException(nameof(runtimeVitals));
            progress = runtimeProgress ?? throw new ArgumentNullException(nameof(runtimeProgress));
            actor = GetComponentInParent<GameplayActor>();
            mitigate = mitigation;
        }

        public DamageResult ReceiveHit(HitRequest request)
        {
            if (!CanReceiveHits || !request.IsValid) return new DamageResult(0, vitals?.Health ?? 0);
            if (actor && actor.EvadesHits) return new DamageResult(0, vitals.Health, evaded: true);
            var stats = progress.Stats;
            float adjusted = mitigate == null ? CombatRules.Mitigate(request.Damage, stats.Defense) : mitigate(request.Damage, stats.Defense);
            if (!float.IsFinite(adjusted) || adjusted < 0) throw new InvalidOperationException("Invalid armor mitigation.");
            float damage = Mathf.Min(vitals.Health, adjusted);
            vitals.ChangeHealth(-damage, stats.MaxHealth);
            return new DamageResult(damage, vitals.Health);
        }
    }
}
