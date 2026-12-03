using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.EggCondition
{
    public sealed class EggCustodyAdapter : IEggCustody
    {
        public const int SectionVersion = 1;
        private static readonly Predicate<EggAccess> CheckMove = CanMove;
        private static readonly Predicate<EggAccess> CheckRoll = CanRoll;
        private static readonly Predicate<EggAccess> CheckDrop = CanDrop;

        private readonly IEggLedgerWorld ledger;
        private readonly EggConditionSystem condition;
        private readonly Dictionary<ActionEffectKey, EggMoveReceipt> receipts = new();

        public event Action<EggMoved> Moved;

        public EggCustodyAdapter(IEggLedgerWorld ledger, EggConditionSystem condition,
            IEnumerable<EggMoveReceipt> savedReceipts = null)
        {
            this.ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            this.condition = condition ?? throw new ArgumentNullException(nameof(condition));
            if (savedReceipts == null) return;
            foreach (var receipt in savedReceipts)
            {
                if (!ValidRequest(receipt) || receipt.CommittedRevision <= receipt.ExpectedRevision ||
                    !condition.TryRead(receipt.Egg, out _) || !receipts.TryAdd(receipt.Key, receipt))
                    throw new ArgumentException("Invalid or duplicate egg transfer receipt.");
            }
        }

        public EggMoveReceipt[] Capture()
        {
            var saved = new EggMoveReceipt[receipts.Count];
            receipts.Values.CopyTo(saved, 0);
            return saved;
        }

        public bool TryLocate(Guid egg, out string containerId, out AgentWorldPoint location, out long revision) =>
            ledger.TryRead(egg, out _, out _, out containerId, out location, out revision);

        public bool TryMove(in ActionEffectKey moveKey, long tick, Guid egg, long expectedRevision,
            EggMove move, string targetContainerId, in AgentWorldPoint target, out long committedRevision) =>
            TryCommit(new EggMoveReceipt(moveKey, egg, tick, expectedRevision, 0, move, targetContainerId, target, false),
                out committedRevision);

        public bool TryDropOnDeath(in ActionEffectKey key, long tick, Guid egg, long expectedRevision,
            in AgentWorldPoint target, out long committedRevision) =>
            TryCommit(new EggMoveReceipt(key, egg, tick, expectedRevision, 0, EggMove.PutDown, null, target, true),
                out committedRevision);

        public bool TryTransferFrom(in ActionEffectKey key, long tick, Guid egg, long expectedRevision,
            string requiredSource, string targetContainer, in AgentWorldPoint target, out long committedRevision)
        {
            committedRevision = default;
            return !string.IsNullOrWhiteSpace(requiredSource) && TryCommit(new EggMoveReceipt(key, egg,
                tick, expectedRevision, 0, EggMove.Transfer, targetContainer, target, false, requiredSource),
                out committedRevision);
        }

        private bool TryCommit(in EggMoveReceipt request, out long committedRevision)
        {
            committedRevision = default;
            if (receipts.TryGetValue(request.Key, out var saved))
            {
                if (!saved.Matches(request)) return false;
                committedRevision = saved.CommittedRevision;
                return true;
            }

            if (!ValidRequest(request) || !condition.TryRead(request.Egg, out _) ||
                !ledger.TryRead(request.Egg, out var entry, out var subject, out var source, out var origin, out var revision) ||
                entry == Guid.Empty || !subject.Equals(request.Key.Recipient.Value) || revision != request.ExpectedRevision ||
                request.RequiredSourceContainerId != null && request.RequiredSourceContainerId != source)
                return false;

            condition.Step(request.Egg, request.Tick);
            if (!condition.IsLiveAt(request.Egg, request.Tick)) return false;

            var check = request.DeathDrop ? CheckDrop : request.Move == EggMove.Roll ? CheckRoll : CheckMove;
            if (!ledger.TryCommit(request, entry, source, check, out long nextRevision, out var location)) return false;
            if (nextRevision <= revision)
                throw new InvalidOperationException("Egg ledger committed without advancing custody revision.");

            var fact = new EggMoveReceipt(request.Key, request.Egg, request.Tick, revision, nextRevision,
                request.Move, request.TargetContainerId, request.Target, request.DeathDrop,
                request.RequiredSourceContainerId);
            receipts.Add(request.Key, fact);
            committedRevision = nextRevision;
            Moved?.Invoke(new EggMoved(fact, origin, location));
            return true;
        }

        private static bool CanMove(EggAccess access) => access.ActorAlive && access.Contact && access.InReach &&
            access.SourceOpen && access.TargetOpen && access.HasRoom && access.SocketUsable &&
            access.Supported && !access.Guarded;

        private static bool CanRoll(EggAccess access) =>
            CanMove(access) && access.Loose && !access.InMotionDanger && !access.ActorFleeing;

        private static bool CanDrop(EggAccess access) => access.VerifiedDeathDrop && access.Supported && access.HasRoom;

        private static bool ValidRequest(in EggMoveReceipt request) =>
            request.Egg != Guid.Empty && request.ExpectedRevision >= 0 && request.Tick >= 0 &&
            request.Key.Recipient is { Kind: SubjectKind.WorldObject } recipient &&
            !string.IsNullOrWhiteSpace(recipient.InstanceId) && recipient.Generation >= 0 &&
            request.Key.Execution.Driver.Kind == SubjectKind.Agent &&
            !string.IsNullOrWhiteSpace(request.Key.Execution.Driver.InstanceId) &&
            request.Key.Execution.Driver.Generation >= 0 && request.Key.Execution.Number >= 0 &&
            request.Key.Ordinal >= 0 && !string.IsNullOrWhiteSpace(request.Key.EffectId) &&
            !string.IsNullOrWhiteSpace(request.Target.RegionId) &&
            float.IsFinite(request.Target.Position.x) && float.IsFinite(request.Target.Position.y) &&
            float.IsFinite(request.Target.Position.z) && (request.Move switch
            {
                EggMove.PutDown or EggMove.Roll => request.TargetContainerId == null,
                EggMove.PickUp or EggMove.Transfer => !request.DeathDrop &&
                    !string.IsNullOrWhiteSpace(request.TargetContainerId),
                _ => false
            });
    }
}
