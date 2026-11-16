using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Damage
{
    public sealed class HealthReceiver : MonoBehaviour, IDamageReceiver
    {
        [SerializeField, Min(1)] private float maximumHealth = 100;
        public float CurrentHealth { get; private set; }
        public float MaximumHealth => maximumHealth;
        public bool CanReceiveHits => isActiveAndEnabled && CurrentHealth > 0;
        public event Action<HitRequest, DamageResult> Damaged;
        private void Awake() => ResetToFull();

        public void ResetToFull()
        {
            if (!float.IsFinite(maximumHealth) || maximumHealth <= 0) throw new InvalidOperationException("Invalid maximum health.");
            CurrentHealth = maximumHealth;
        }

        public DamageResult ReceiveHit(HitRequest request)
        {
            if (!CanReceiveHits || !request.IsValid) return new DamageResult(0, CurrentHealth);
            float amount = Mathf.Min(CurrentHealth, request.Damage);
            CurrentHealth -= amount;
            var result = new DamageResult(amount, CurrentHealth);
            Damaged?.Invoke(request, result);
            return result;
        }
    }
}
