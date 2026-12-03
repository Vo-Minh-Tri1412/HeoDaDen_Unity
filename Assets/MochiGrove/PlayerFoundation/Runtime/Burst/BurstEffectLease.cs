using System;
using MochiGrove.Gameplay.Runtime.Abilities;

namespace MochiGrove.PlayerFoundation.Runtime.Burst
{
    /// <summary>A single-use prepared effect. Dispose before activation releases its claimed capacity.</summary>
    public sealed class BurstEffectLease : IBurstReservation
    {
        private Action activate;
        private Action release;
        private readonly Func<AbilityFailure> validate;

        public BurstEffectLease(Action activate, Action release = null, Func<AbilityFailure> validate = null)
        {
            this.activate = activate ?? throw new ArgumentNullException(nameof(activate));
            this.release = release;
            this.validate = validate;
        }

        public AbilityFailure Revalidate() => activate == null ? AbilityFailure.StaleHandle :
            validate?.Invoke() ?? AbilityFailure.None;

        internal static AbilityFailure CheckReadiness(IBurstReservation reservation) =>
            reservation is BurstEffectLease lease ? lease.Revalidate() : AbilityFailure.None;

        public void Activate()
        {
            var commit = activate ?? throw new InvalidOperationException("Inactive Burst reservation.");
            activate = null;
            commit();
        }

        public void Dispose()
        {
            activate = null;
            var returnCapacity = release;
            release = null;
            returnCapacity?.Invoke();
        }
    }
}
