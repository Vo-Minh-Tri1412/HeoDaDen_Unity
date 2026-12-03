using System;
using MochiGrove.Gameplay.Runtime.Actor;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Damage
{
    public sealed class HealthReceiver : MonoBehaviour, IDamageReceiver
    {
        [SerializeField, Min(1)] private float maximumHealth = 100;
        private GameplayActor actor;
        public float CurrentHealth { get; private set; }
        public float MaximumHealth => maximumHealth;
        public bool CanReceiveHits => isActiveAndEnabled && CurrentHealth > 0;
        public event Action<HitRequest, DamageResult> Damaged;
        private void Awake()
        {
            actor = GetComponentInParent<GameplayActor>();
            ResetToFull();
        }

        public void ResetToFull()
        {
            if (!float.IsFinite(maximumHealth) || maximumHealth <= 0) throw new InvalidOperationException("Invalid maximum health.");
            CurrentHealth = maximumHealth;
        }

        public DamageResult ReceiveHit(HitRequest request)
        {
            if (!CanReceiveHits || !request.IsValid) return new DamageResult(0, CurrentHealth);
            if (actor && actor.EvadesHits) return new DamageResult(0, CurrentHealth, evaded: true);
            float amount = DamageRules.Resolve(request.Damage, CurrentHealth);
            CurrentHealth -= amount;
            var result = new DamageResult(amount, CurrentHealth);
            Damaged?.Invoke(request, result);
            return result;
        }

        public void RestoreHealth(float value)
        {
            if (!float.IsFinite(value) || value < 0 || value > maximumHealth)
                throw new ArgumentOutOfRangeException(nameof(value));
            CurrentHealth = value;
        }
    }
}
