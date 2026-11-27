namespace MochiGrove.Gameplay.Runtime.Abilities
{
    public interface IProjectileObserverFactory
    {
        AbilityFailure TryPrepare(ProjectileRequest request, out IProjectileObserver observer);
    }
}
