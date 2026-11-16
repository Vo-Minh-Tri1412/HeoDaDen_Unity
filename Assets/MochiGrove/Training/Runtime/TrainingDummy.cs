using System;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;
namespace MochiGrove.Training.Runtime
{
    public sealed class TrainingDummy : MonoBehaviour
    {
        [SerializeField] private HealthReceiver health;
        [SerializeField, Min(0.02f)] private float resetDelaySeconds = 0.5f;
        private SimulationClock clock;
        private long rearmAt = -1;
        public HealthReceiver Health => health;
        public void Validate()
        {
            if (health == null || !float.IsFinite(resetDelaySeconds) || resetDelaySeconds <= 0) throw new InvalidOperationException("Dummy health/reset settings invalid.");
        }
        public void Bind(SimulationClock simulation) { Validate(); clock = simulation; ResetState(); }
        private void OnEnable() { if (health != null) health.Damaged += OnDamaged; }
        private void OnDisable() { if (health != null) health.Damaged -= OnDamaged; clock = null; }
        private void OnDamaged(HitRequest request, DamageResult result)
        {
            if (result.RemainingHealth <= 0 && clock != null) rearmAt = clock.Tick + Mathf.Max(1, Mathf.RoundToInt(resetDelaySeconds * SimulationClock.TicksPerSecond));
        }
        public void Step() { if (clock != null && rearmAt >= 0 && clock.Tick >= rearmAt) ResetState(); }
        public void ResetState() { health.ResetToFull(); rearmAt = -1; }
    }
}
