using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;
using MochiGrove.Gameplay.Runtime.Timing;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    internal sealed class MeleeActorState
    {
        internal readonly SubjectRef Actor;
        internal readonly MeleeResourceProfile Profile;
        internal double Stamina, Balance;
        internal float BalanceCap;
        internal long StaminaReady, BalanceReady, ReactionUntil;
        internal ReactionKind Reaction;
        internal long RequestSequence, ExecutionNumber;
        internal MeleeIntent LastIntent;
        internal readonly MeleeRun RunSlot = new();
        internal MeleeRun Run;
        internal (MeleeIntent intent, long expires)? Buffered;
        internal (MeleeGuardProfile profile, ActionExecutionId lease, long start, Guid grip)? Guard;

        internal MeleeActorState(SubjectRef actor, MeleeResourceProfile profile, float stamina, float balance)
        {
            (Actor, Profile) = (actor, profile);
            Stamina = profile.Stamina * stamina;
            BalanceCap = profile.Balance;
            Balance = BalanceCap * balance;
        }

        internal void Spend(float amount, long tick)
        {
            if (amount <= 0) return;
            Stamina = Math.Max(0, Stamina - amount);
            StaminaReady = tick + Profile.StaminaDelay;
        }

        internal void SetBalanceCap(float stance, float functionalSupport)
        {
            BalanceCap = Profile.Balance * stance * functionalSupport;
            Balance = Math.Min(BalanceCap, Balance);
        }

        internal void Regen(long first, long last)
        {
            long staminaCount = Math.Max(0, last - Math.Max(first, StaminaReady) + 1);
            long balanceCount = Math.Max(0, last - Math.Max(first, BalanceReady) + 1);
            Stamina = Math.Min(Profile.Stamina, Stamina + staminaCount * (double)Profile.StaminaPerSecond /
                SimulationClock.TicksPerSecond);
            Balance = Math.Min(BalanceCap, Balance + balanceCount * (double)Profile.BalancePerSecond /
                SimulationClock.TicksPerSecond);
        }

        internal void ExpireReaction(long tick, bool grounded)
        {
            if (Reaction == ReactionKind.None || Reaction == ReactionKind.Death || tick < ReactionUntil) return;
            if (Reaction == ReactionKind.Stagger && grounded)
                Balance = Math.Min(BalanceCap, Math.Max(Balance, Profile.StandReady));
            Reaction = ReactionKind.None;
            ReactionUntil = 0;
        }
    }
}
