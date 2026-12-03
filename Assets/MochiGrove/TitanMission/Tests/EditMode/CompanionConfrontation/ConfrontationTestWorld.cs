using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.TitanMission.Runtime.CompanionConfrontation;

namespace MochiGrove.TitanMission.Tests.EditMode.CompanionConfrontation
{
    internal sealed class ConfrontationTestWorld : IConfrontationWorld, IConfrontationRecoveryWorld
    {
        internal int Affinity = 50, SoldierGeneration = 2;
        internal bool Qualified = true, Knowledge, Meeting, Terminal, ValidEffect = true;
        internal bool DeathCommitted;
        internal int Finishes, Deaths, Wakes, Victories;
        internal StepSupport Support = StepSupport.Ready;
        internal AgentWorldPoint WakePoint;

        public bool IsQualifiedMercy(string attempt, in AgentEvidence identification, in PhysicalActionOutcome release) =>
            Qualified && release.Effect.Request.Target.Subject.Generation == SoldierGeneration;
        public bool KnowsMercy(in SubjectRef companion, string incidentId, string observationId, string releaseId,
            string knownEvidenceId, long tick) => Knowledge && knownEvidenceId == "known";
        public bool CanMeet(in SubjectRef player, in SubjectRef companion, string meetingFactId, long tick) => Meeting;
        public bool IsDuelEffect(string duelId, in Incapacitated outcome) => ValidEffect;
        public bool IsEggTerminal(long tick) => Terminal;
        public int ReadAffinity(AgentId companion, AgentId player) => Affinity;
        public StepSupport ReadCollapseSupport(in AgentWorldPoint collapse, long tick) => Support;
        public bool TryCommitVictory(string duelId, long tick) { Victories++; return true; }
        public bool TryRequestFinishingEffect(string duelId, long tick) { Finishes++; return true; }
        public bool TryGetDeathReceipt(string duelId, long tick, out string receiptId)
        {
            receiptId = DeathCommitted ? "death" : null;
            return DeathCommitted;
        }

        public bool TryContinueDeath(string duelId, string receiptId, long tick) { Deaths++; return true; }

        public bool TryWakeLiving(string duelId, in AgentWorldPoint collapse, long tick)
        {
            Wakes++;
            WakePoint = collapse;
            return true;
        }
    }
}
