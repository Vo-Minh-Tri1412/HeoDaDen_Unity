using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Runtime.CompanionConfrontation
{
    public interface IConfrontationRecoveryWorld
    {
        bool IsEggTerminal(long tick);
        // Commits the break in contact under duelId and succeeds on retry after a committed break.
        bool TryCutContact(string duelId, long tick);
        bool TryRequestFinishingEffect(string duelId, long tick);
        bool TryGetDeathReceipt(string duelId, long tick, out string receiptId);
        // This is a chapter outcome. The matching finishing effect bypasses the normal respawn route.
        bool TryCommitBadEnding(string duelId, string receiptId, long tick);
        StepSupport ReadCollapseSupport(in AgentWorldPoint collapse, long tick);
        // The writer rechecks support and commits the living wake under the duel ID.
        bool TryWakeLiving(string duelId, in AgentWorldPoint collapse, long tick);
    }
}
