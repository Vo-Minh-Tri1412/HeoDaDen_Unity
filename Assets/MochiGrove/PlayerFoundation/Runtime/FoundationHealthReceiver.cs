using MochiGrove.Gameplay.Runtime.Damage;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    public sealed class FoundationHealthReceiver : MonoBehaviour, IDamageReceiver
    {
        private FoundationVitals vitals;
        private FoundationProgress progress;
        public bool CanReceiveHits => isActiveAndEnabled && vitals != null && vitals.Health > 0;

        internal void Bind(FoundationVitals runtimeVitals, FoundationProgress runtimeProgress)
        { vitals = runtimeVitals; progress = runtimeProgress; }

        public DamageResult ReceiveHit(HitRequest request)
        {
            if (!CanReceiveHits || !request.IsValid) return new DamageResult(0, vitals?.Health ?? 0);
            var stats = progress.Stats;
            float damage = Mathf.Min(vitals.Health, request.Damage / (1 + stats.Defense * .08f));
            vitals.ChangeHealth(-damage, stats.MaxHealth);
            return new DamageResult(damage, vitals.Health);
        }
    }
}
