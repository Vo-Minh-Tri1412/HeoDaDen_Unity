using System;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    public sealed class MeleeGuardProfile
    {
        public string Id { get; }
        public string GripSocketId { get; }
        public string TransferPartId { get; }
        public float ArcDot { get; }
        public MeleeChannel Channels { get; }
        public float Upkeep { get; }
        public int ParryTicks { get; }
        public float ParryCost { get; }
        private readonly float baseCost, impactSlope, blockHp, blockImpact;

        public MeleeGuardProfile(string id, string gripSocketId, string transferPartId, MeleeChannel channels,
            float halfArc, float upkeep, (float cost, int ticks) parry, (float cost, float slope, float hp, float impact) block)
        {
            if (string.IsNullOrWhiteSpace(id) || channels == 0 ||
                (channels & ~(MeleeChannel.Blunt | MeleeChannel.Cut | MeleeChannel.Pierce)) != 0 ||
                !(halfArc > 0 && halfArc <= 180) || !MeleeRules.Nonnegative(upkeep) ||
                !MeleeRules.Nonnegative(parry.cost) || parry.cost == 0 || parry.ticks < 0 || parry.ticks > 12 ||
                !MeleeRules.Nonnegative(block.cost) || block.cost == 0 || !MeleeRules.Nonnegative(block.slope) ||
                !MeleeRules.Unit(block.hp) || !MeleeRules.Unit(block.impact))
                throw new ArgumentException("Invalid Melee guard definition.");

            (Id, GripSocketId, TransferPartId, Channels, Upkeep) = (id, gripSocketId, transferPartId, channels, upkeep);
            ArcDot = halfArc == 90 ? 0 : (float)Math.Cos(halfArc * Math.PI / 180);
            (ParryCost, ParryTicks) = parry;
            (baseCost, impactSlope, blockHp, blockImpact) = block;
        }

        public (ImpactKind kind, float spend, float damage, float impact) Resolve(
            long elapsed, bool parryable, float stamina, float incomingImpact)
        {
            if (elapsed >= 0 && elapsed < ParryTicks && parryable && stamina >= ParryCost)
                return (ImpactKind.Parried, ParryCost, 0, 0);

            float cost = baseCost + impactSlope * incomingImpact;
            if (stamina >= cost) return (ImpactKind.Blocked, cost, blockHp, blockImpact);
            float fraction = stamina / cost;
            return (ImpactKind.GuardBroken, stamina, 1 + fraction * (blockHp - 1), 1 + fraction * (blockImpact - 1));
        }
    }
}
