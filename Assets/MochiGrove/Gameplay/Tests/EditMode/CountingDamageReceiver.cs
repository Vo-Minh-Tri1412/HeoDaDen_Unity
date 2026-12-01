using MochiGrove.Gameplay.Runtime.Damage;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class CountingDamageReceiver : IDamageReceiver
    {
        public bool CanReceiveHits => Health > 0;
        public float Health { get; private set; } = 100;
        public int Hits { get; private set; }
        public bool Evading { get; set; }
        public DamageResult ReceiveHit(HitRequest request)
        {
            if (Evading) return new DamageResult(0, Health, evaded: true);
            float amount = System.Math.Min(Health, request.Damage);
            Health -= amount; ++Hits;
            return new DamageResult(amount, Health);
        }
    }
}
