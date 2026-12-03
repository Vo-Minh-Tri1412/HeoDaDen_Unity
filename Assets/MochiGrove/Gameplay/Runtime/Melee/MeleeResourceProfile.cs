using System;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    public sealed class MeleeResourceProfile
    {
        public string Id { get; }
        public float Stamina { get; }
        public float Balance { get; }
        public float ReferenceMass { get; }
        public float StandReady { get; }
        public float StaminaPerSecond { get; }
        public float BalancePerSecond { get; }
        public int StaminaDelay { get; }
        public int BalanceDelay { get; }
        public float HoldPerSecond { get; }
        public float FlinchLoad { get; }
        public float StunImpact { get; }
        public float KnockdownLoad { get; }
        public MeleeCurve Effort { get; }
        public float MinEffort { get; }
        public float MaxEffort { get; }

        private readonly int[] reactionTicks;

        public MeleeResourceProfile(string id, float stamina, float balance, float referenceMass, float standReady,
            (float rate, int delay) staminaRegen, (float rate, int delay) balanceRegen, float holdPerSecond,
            (MeleeCurve curve, float min, float max) effort,
            (float flinch, float stun, float knockdown) thresholds,
            int flinchTicks, int staggerTicks, int stunTicks, int knockdownTicks)
        {
            if (string.IsNullOrWhiteSpace(id) || !MeleeRules.Nonnegative(stamina) || stamina == 0 ||
                !MeleeRules.Nonnegative(balance) || balance == 0 || !MeleeRules.Nonnegative(referenceMass) ||
                referenceMass == 0 || !MeleeRules.Nonnegative(standReady) || standReady > balance ||
                !MeleeRules.Nonnegative(staminaRegen.rate) || staminaRegen.delay < 0 || staminaRegen.delay > 300 ||
                !MeleeRules.Nonnegative(balanceRegen.rate) || balanceRegen.delay < 0 || balanceRegen.delay > 300 ||
                !MeleeRules.Nonnegative(holdPerSecond) || effort.curve == null ||
                !MeleeRules.Nonnegative(effort.min) || !MeleeRules.Nonnegative(effort.max) ||
                effort.min == 0 || effort.min > effort.max || !MeleeRules.Nonnegative(thresholds.flinch) ||
                !MeleeRules.Nonnegative(thresholds.stun) || !MeleeRules.Nonnegative(thresholds.knockdown) ||
                flinchTicks <= 0 || staggerTicks <= 0 || stunTicks <= 0 || knockdownTicks <= 0)
                throw new ArgumentException("Invalid Melee resource definition.");

            (Id, Stamina, Balance, ReferenceMass, StandReady) = (id, stamina, balance, referenceMass, standReady);
            (StaminaPerSecond, StaminaDelay) = staminaRegen;
            (BalancePerSecond, BalanceDelay) = balanceRegen;
            HoldPerSecond = holdPerSecond;
            (Effort, MinEffort, MaxEffort) = effort;
            (FlinchLoad, StunImpact, KnockdownLoad) = thresholds;
            reactionTicks = new[] { 0, flinchTicks, staggerTicks, stunTicks, knockdownTicks };
        }

        internal long ReactionEnd(ReactionKind reaction, long tick) =>
            reaction == ReactionKind.Death ? long.MaxValue : tick + reactionTicks[(int)reaction];
    }
}
