using System;

namespace MochiGrove.Agents.Runtime.EggCondition
{
    public sealed class EggWildlifeWorld : IWildlifeWorld
    {
        private readonly string rollEffectId;
        private readonly IWildlifeWorld otherActions;
        private readonly IEggRollWorld rollWorld;
        private readonly IEggCustody custody;

        public EggWildlifeWorld(string rollEffectId, IWildlifeWorld otherActions, IEggRollWorld rollWorld,
            IEggCustody custody)
        {
            if (string.IsNullOrWhiteSpace(rollEffectId)) throw new ArgumentException("Missing authored roll effect ID.");
            this.rollEffectId = rollEffectId;
            this.otherActions = otherActions ?? throw new ArgumentNullException(nameof(otherActions));
            this.rollWorld = rollWorld ?? throw new ArgumentNullException(nameof(rollWorld));
            this.custody = custody ?? throw new ArgumentNullException(nameof(custody));
        }

        public bool CanExecute(in WildlifeActionRequest request) => request.WorldEffectId == rollEffectId
            ? TryPrepare(request, out _)
            : otherActions.CanExecute(request);

        public bool TryCommit(in WildlifeActionRequest request, out AgentWorldPoint effectLocation)
        {
            if (request.WorldEffectId != rollEffectId) return otherActions.TryCommit(request, out effectLocation);
            effectLocation = default;
            if (!TryPrepare(request, out var move) ||
                !custody.TryMove(move.Key, move.Tick, move.Egg, move.ExpectedRevision, EggMove.Roll, null,
                    move.Target, out _))
                return false;
            // The roll transaction relocates to the prepared endpoint exactly or rejects it.
            effectLocation = move.Target;
            return true;
        }

        private bool TryPrepare(in WildlifeActionRequest request, out EggMoveReceipt move) =>
            rollWorld.TryPrepareRoll(request, out move) && move.Tick == request.Tick &&
            move.Key.Execution.Driver.InstanceId == request.Actor.Value && move.Key.Execution.Number == request.Execution &&
            move.Key.EffectId == rollEffectId && move.Move == EggMove.Roll;
    }
}
