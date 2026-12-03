using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.EggCondition
{
    public readonly struct EggMoveReceipt
    {
        public readonly ActionEffectKey Key;
        public readonly Guid Egg;
        public readonly long Tick, ExpectedRevision, CommittedRevision;
        public readonly EggMove Move;
        public readonly string TargetContainerId;
        public readonly string RequiredSourceContainerId;
        public readonly AgentWorldPoint Target;
        public readonly bool DeathDrop;

        public EggMoveReceipt(ActionEffectKey key, Guid egg, long tick, long expectedRevision, long committedRevision,
            EggMove move, string targetContainerId, AgentWorldPoint target, bool deathDrop,
            string requiredSourceContainerId = null) =>
            (Key, Egg, Tick, ExpectedRevision, CommittedRevision, Move, TargetContainerId, Target, DeathDrop,
                RequiredSourceContainerId) =
            (key, egg, tick, expectedRevision, committedRevision, move, targetContainerId, target, deathDrop,
                requiredSourceContainerId);

        internal bool Matches(in EggMoveReceipt other) => Egg == other.Egg && Tick == other.Tick &&
            ExpectedRevision == other.ExpectedRevision && Move == other.Move && TargetContainerId == other.TargetContainerId &&
            Target.RegionId == other.Target.RegionId && Target.Position.Equals(other.Target.Position) &&
            DeathDrop == other.DeathDrop && RequiredSourceContainerId == other.RequiredSourceContainerId;
    }
}
