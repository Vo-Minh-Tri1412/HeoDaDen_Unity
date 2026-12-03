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
        private DamageMitigation mitigation;
        public bool CanReceiveHits => isActiveAndEnabled && vitals != null && vitals.Health > 0;

        public void Bind(FoundationVitals runtimeVitals, FoundationProgress runtimeProgress,
            DamageMitigation mitigation = DamageMitigation.Proportional)
        {
            vitals = runtimeVitals ?? throw new ArgumentNullException(nameof(runtimeVitals));
            progress = runtimeProgress ?? throw new ArgumentNullException(nameof(runtimeProgress));
            actor = GetComponentInParent<GameplayActor>();
            this.mitigation = mitigation;
        }

        public DamageResult ReceiveHit(HitRequest request)
        {
            if (!CanReceiveHits || !request.IsValid) return new DamageResult(0, vitals?.Health ?? 0);
            if (actor && actor.EvadesHits) return new DamageResult(0, vitals.Health, evaded: true);
            var stats = progress.Stats;
            float damage = DamageRules.Resolve(request.Damage, vitals.Health, stats.Defense, mitigation);
            vitals.ApplyHit(damage, stats.MaxHealth, request.AbilityId);
            return new DamageResult(damage, vitals.Health);
        }
    }
}
