using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.WorldObjects;

namespace MochiGrove.PlayerFoundation.Runtime.Burst
{
    /// <summary>Compose the supported influence leases into one atomic cast preparation.</summary>
    public sealed class BurstWorldPreparation : IBurstPreparation
    {
        private readonly Func<string, BurstOutcomeProfile> profileById;
        private readonly Func<string, MagicElement> elementById;
        private readonly Func<BurstPlan, BurstRadialProfile, WorldInfluenceProfile, (AbilityFailure, IBurstReservation)> radial;
        private readonly Func<BurstPlan, BurstRingProfile, (AbilityFailure, IBurstReservation)> ring;

        public BurstWorldPreparation(Func<string, BurstOutcomeProfile> profileById, Func<string, MagicElement> elementById,
            Func<BurstPlan, BurstRadialProfile, WorldInfluenceProfile, (AbilityFailure, IBurstReservation)> radial,
            Func<BurstPlan, BurstRingProfile, (AbilityFailure, IBurstReservation)> ring)
        {
            this.profileById = profileById ?? throw new ArgumentNullException(nameof(profileById));
            this.elementById = elementById ?? throw new ArgumentNullException(nameof(elementById));
            this.radial = radial ?? throw new ArgumentNullException(nameof(radial));
            this.ring = ring ?? throw new ArgumentNullException(nameof(ring));
        }

        public AbilityFailure TryPrepare(in BurstPlan plan, out IBurstReservation reservation)
        {
            reservation = null;
            switch (profileById(plan.ProfileId))
            {
                case BurstRingProfile ringProfile:
                    var (failure, lease) = ring(plan, ringProfile);
                    reservation = lease;
                    return failure;

                case BurstRadialProfile radialProfile:
                    var element = elementById(plan.ElementId);
                    if (!element || element.PureMana || element.Influences.Count == 0)
                        return AbilityFailure.InvalidRequest;
                    return PrepareRadial(plan, radialProfile, element.Influences, out reservation);

                default:
                    return AbilityFailure.InvalidRequest;
            }
        }

        private AbilityFailure PrepareRadial(in BurstPlan plan, BurstRadialProfile profile,
            IReadOnlyList<WorldInfluenceProfile> influences, out IBurstReservation reservation)
        {
            reservation = null;
            var parts = new List<IBurstReservation>(influences.Count);
            try
            {
                foreach (var influence in influences)
                {
                    var (failure, lease) = radial(plan, profile, influence);
                    if (lease != null) parts.Add(lease);
                    if (failure != AbilityFailure.None) return failure;
                    if (lease == null) return AbilityFailure.InvalidRequest;
                }
                reservation = new BurstEffectLease(() =>
                {
                    foreach (var part in parts) part.Activate();
                }, () => DisposeParts(parts), () =>
                {
                    foreach (var part in parts)
                    {
                        var result = BurstEffectLease.CheckReadiness(part);
                        if (result != AbilityFailure.None) return result;
                    }
                    return AbilityFailure.None;
                });
                return AbilityFailure.None;
            }
            finally
            {
                if (reservation == null) DisposeParts(parts);
            }
        }

        private static void DisposeParts(List<IBurstReservation> parts)
        {
            for (int i = parts.Count - 1; i >= 0; --i) parts[i].Dispose();
        }
    }
}
