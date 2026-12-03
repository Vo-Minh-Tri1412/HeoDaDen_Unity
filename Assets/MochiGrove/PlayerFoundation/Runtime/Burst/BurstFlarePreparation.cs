using System;
using MochiGrove.Gameplay.Runtime.Abilities;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime.Burst
{
    public sealed class BurstFlarePreparation
    {
        private readonly Func<string, Vector3, Vector3, AbilityFailure> corridor;
        private readonly Func<BurstFlareState, (AbilityFailure, IBurstReservation)> reserveTrace;

        public BurstFlarePreparation(Func<string, Vector3, Vector3, AbilityFailure> corridor,
            Func<BurstFlareState, (AbilityFailure, IBurstReservation)> reserveTrace)
        {
            this.corridor = corridor ?? throw new ArgumentNullException(nameof(corridor));
            this.reserveTrace = reserveTrace ?? throw new ArgumentNullException(nameof(reserveTrace));
        }

        public (AbilityFailure, IBurstReservation) Prepare(BurstFlareState flare)
        {
            var origin = flare.Plan.Origin;
            var top = origin + Vector3.up * flare.Height;
            string region = flare.Plan.RegionId;
            var failure = corridor(region, origin, top);
            if (failure != AbilityFailure.None) return (failure, null);

            var (status, lease) = reserveTrace(flare);
            if (status != AbilityFailure.None || lease == null)
            {
                lease?.Dispose();
                return (status != AbilityFailure.None ? status : AbilityFailure.InvalidRequest, null);
            }
            return (AbilityFailure.None, new BurstEffectLease(lease.Activate, lease.Dispose, () =>
            {
                var ready = corridor(region, origin, top);
                return ready == AbilityFailure.None ? BurstEffectLease.CheckReadiness(lease) : ready;
            }));
        }
    }
}
