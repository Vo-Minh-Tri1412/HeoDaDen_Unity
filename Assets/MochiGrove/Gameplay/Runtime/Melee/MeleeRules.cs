using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    public static class MeleeRules
    {
        public static bool Unit(float value) => value >= 0 && value <= 1;
        internal static bool Nonnegative(float value) => float.IsFinite(value) && value >= 0;
        internal static bool Agent(in SubjectRef value) =>
            value.Kind == SubjectKind.Agent && !string.IsNullOrWhiteSpace(value.InstanceId) && value.Generation >= 0;

        public static ushort QuantizeTime(double fraction)
        {
            if (!(fraction >= 0 && fraction <= 1)) throw new ArgumentOutOfRangeException(nameof(fraction));
            return (ushort)Math.Floor(fraction * ushort.MaxValue + 0.5);
        }

        // The geometry adapter supplies a conservative bound including rotational endpoint travel.
        public static int Subdivisions(float relativeTravel, float smallestThickness, int limit)
        {
            if (!Nonnegative(relativeTravel) || !float.IsFinite(smallestThickness) ||
                smallestThickness <= 0 || limit <= 0) return 0;
            double required = Math.Ceiling(2.0 * relativeTravel / smallestThickness);
            return required <= limit ? Math.Max(1, (int)required) : 0;
        }

        public static bool TryLoadRatio(float carriedKg, float capacityKg, out float ratio)
        {
            ratio = 0;
            if (!Nonnegative(carriedKg) || !Nonnegative(capacityKg)) return false;
            if (capacityKg == 0) return carriedKg == 0;
            ratio = carriedKg >= capacityKg ? 1 : carriedKg / capacityKg;
            return true;
        }

        internal static int CompareSubject(SubjectRef? a, SubjectRef? b)
        {
            if (!a.HasValue || !b.HasValue) return a.HasValue.CompareTo(b.HasValue);
            int id = StringComparer.Ordinal.Compare(a.Value.InstanceId, b.Value.InstanceId);
            return id != 0 ? id : a.Value.Generation.CompareTo(b.Value.Generation);
        }

        public static float BalanceLoad(float impact, float referenceMass, float mass, float support, float stamina) =>
            impact * Math.Clamp(referenceMass / mass, 0.25f, 3f) * (2f - support) * (1f + 0.5f * (1f - stamina));

        public static float PartCondition(float condition, float appliedHp, float injuryCapacity) =>
            Math.Clamp(condition - appliedHp / injuryCapacity, 0, 1);

        public static (float damage, float impact) Landing(float normalSpeed, float safeSpeed, float damage, float impact)
        {
            float excess = Math.Max(0, normalSpeed - safeSpeed);
            return (damage * excess * excess, impact * excess);
        }

        internal static ReactionKind Reaction(float remainingHp, bool lostSupport, bool canKnockdown, bool canStun,
            float impact, float load, float balance, MeleeResourceProfile profile)
        {
            if (remainingHp <= 0) return ReactionKind.Death;
            if (lostSupport || (canKnockdown && load >= profile.KnockdownLoad)) return ReactionKind.Knockdown;
            if (canStun && impact >= profile.StunImpact) return ReactionKind.Stun;
            if (balance == 0 && load > 0) return ReactionKind.Stagger;
            return load > 0 && load >= profile.FlinchLoad ? ReactionKind.Flinch : ReactionKind.None;
        }
    }
}
