using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.EggCondition
{
    public interface IEggLedgerWorld
    {
        bool TryRead(Guid egg, out Guid entry, out SubjectRef subject, out string containerId,
            out AgentWorldPoint location, out long revision);

        // Recheck holder chain, reach, support and all access preconditions under one ledger transaction.
        // Compare the source revision again, then move the same entry (or relocate its private roll container).
        // A roll must reach the proposed endpoint exactly. Reject a no-op or a newly blocked endpoint.
        // On failure, leave inventory unchanged, including any prospective ground container.
        bool TryCommit(in EggMoveReceipt request, Guid entry, string sourceContainerId, Predicate<EggAccess> admit,
            out long revision, out AgentWorldPoint location);
    }
}
