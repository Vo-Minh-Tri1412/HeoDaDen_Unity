using MochiGrove.Gameplay.Runtime.Abilities;

namespace MochiGrove.PlayerFoundation.Runtime
{
    /// <summary>The effect preparation adapter owns Burst reservations consumed by Magic before commit.</summary>
    public interface IBurstPreparation
    {
        AbilityFailure TryPrepare(in BurstPlan plan, out IBurstReservation reservation);
    }
}
