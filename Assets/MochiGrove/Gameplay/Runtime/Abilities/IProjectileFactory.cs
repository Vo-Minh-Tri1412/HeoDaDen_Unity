namespace MochiGrove.Gameplay.Runtime.Abilities
{
    public interface IProjectileFactory
    {
        AbilityFailure TryPrepare(ProjectileRequest request, out IProjectileReservation reservation);
    }
}
