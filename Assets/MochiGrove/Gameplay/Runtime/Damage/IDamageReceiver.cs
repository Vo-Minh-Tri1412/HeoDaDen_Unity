namespace MochiGrove.Gameplay.Runtime.Damage
{
    public interface IDamageReceiver
    {
        bool CanReceiveHits { get; }
        DamageResult ReceiveHit(HitRequest request);
    }
}
