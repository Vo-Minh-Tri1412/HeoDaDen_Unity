using System;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    [Serializable]
    public sealed class MeleeActorSave
    {
        public string ActorId, ResourceProfileId;
        public int Generation;
        public double Stamina, Balance;
        public long StaminaReady, BalanceReady, ReactionUntil, RequestSequence, ExecutionNumber;
        public ReactionKind Reaction;
    }
}
