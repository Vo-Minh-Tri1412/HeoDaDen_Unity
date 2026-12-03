using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.TitanMission.Runtime.Betrayal;
using MochiGrove.TitanMission.Runtime.CompanionConfrontation;

namespace MochiGrove.TitanMission.Tests.EditMode.CompanionConfrontation
{
    internal sealed class ConfrontationTestWorld : IConfrontationWorld, IConfrontationRecoveryWorld
    {
        internal int Affinity = 50;
        internal bool AcceptedDeal = true, Meeting, Terminal, ValidEffect = true, ValidResolution = true;
        internal bool DeathCommitted;
        internal int Finishes, BadEndings, Wakes, ContactCuts;
        internal StepSupport Support = StepSupport.Ready;
        internal AgentWorldPoint WakePoint;

        public bool HasAcceptedDeal(string attemptId, string dealId, AgentId beneficiary, long tick) => AcceptedDeal;
        public bool CanMeet(in SubjectRef player, in SubjectRef companion, string meetingFactId, long tick) => Meeting;
        public bool IsDuelEffect(string duelId, in Incapacitated outcome) => ValidEffect;
        public bool IsDownedResolution(string duelId, in SubjectRef player, in SubjectRef companion,
            DownedCompanionOutcome outcome, string factId, long tick) => ValidResolution;
        public bool IsEggTerminal(long tick) => Terminal;
        public int ReadAffinity(AgentId companion, AgentId player) => Affinity;
        public StepSupport ReadCollapseSupport(in AgentWorldPoint collapse, long tick) => Support;
        public bool TryCutContact(string duelId, long tick) { ContactCuts++; return true; }
        public bool TryRequestFinishingEffect(string duelId, long tick) { Finishes++; return true; }
        public bool TryGetDeathReceipt(string duelId, long tick, out string receiptId)
        {
            receiptId = DeathCommitted ? "death" : null;
            return DeathCommitted;
        }

        public bool TryCommitBadEnding(string duelId, string receiptId, long tick)
        {
            if (receiptId != "death")
                return false;
            BadEndings++;
            return true;
        }

        public bool TryWakeLiving(string duelId, in AgentWorldPoint collapse, long tick)
        {
            Wakes++;
            WakePoint = collapse;
            return true;
        }
    }
}
