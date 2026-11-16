using MochiGrove.Gameplay.Runtime.Damage;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class CountingDamageReceiver : IDamageReceiver
    {
        public bool CanReceiveHits => Health > 0;
        public float Health { get; private set; } = 100;
        public int Hits { get; private set; }
        public DamageResult ReceiveHit(HitRequest request)
        {
            float amount = System.Math.Min(Health, request.Damage);
            Health -= amount; ++Hits;
            return new DamageResult(amount, Health);
        }
    }
}
