using System;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.PlayerFoundation.Runtime.Burst;

namespace MochiGrove.PlayerFoundation.Tests.EditMode.Burst
{
    internal sealed class BurstTestPreparation : IBurstPreparation
    {
        internal Action BeforeCommit;
        internal AbilityFailure Failure, Revalidation;
        internal int Opens, Applies, Disposals;
        internal BurstPlan LastPlan;

        public AbilityFailure TryPrepare(in BurstPlan plan, out IBurstReservation reservation)
        {
            LastPlan = plan;
            ++Opens;
            reservation = new BurstEffectLease(() => Applies++, () => Disposals++, () => Revalidation);
            BeforeCommit?.Invoke();
            return Failure;
        }
    }
}
