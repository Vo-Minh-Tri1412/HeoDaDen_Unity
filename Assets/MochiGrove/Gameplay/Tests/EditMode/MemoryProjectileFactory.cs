using MochiGrove.Gameplay.Runtime.Abilities;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class MemoryProjectileFactory : IProjectileFactory
    {
        public AbilityFailure Failure { get; set; }
        public MemoryProjectileReservation LastReservation { get; private set; }
        public AbilityFailure TryPrepare(ProjectileRequest request, out IProjectileReservation reservation)
        {
            reservation = null;
            if (Failure != AbilityFailure.None) return Failure;
            LastReservation = new MemoryProjectileReservation();
            reservation = LastReservation;
            return AbilityFailure.None;
        }
    }
}
