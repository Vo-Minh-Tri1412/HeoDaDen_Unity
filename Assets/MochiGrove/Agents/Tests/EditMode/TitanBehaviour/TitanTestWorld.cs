using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.TitanBehaviour;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;

namespace MochiGrove.Agents.Tests.EditMode.TitanBehaviour
{
    internal sealed class TitanTestWorld : ITitanWorld, IAgentRoutine
    {
        internal bool SensorReady = true, Carrying, Clear = true;
        internal long Execution;
        internal int Cancels, Resumes;
        internal readonly List<MeleeIntent> Attacks = new();

        public bool HasCapability(in SubjectRef mother, string capabilityId) => true;
        public bool PartUsable(in SubjectRef mother, string partId) => SensorReady;
        public bool Carries(in SubjectRef mother, Guid egg) => Carrying;
        public bool CanExecute(in SubjectRef mother, in TitanDecision decision, long tick) => true;
        public bool MatchesEggScent(in SubjectRef mother, Guid egg, in AgentEvidence evidence) =>
            evidence.EvidenceTypeId == "scent.matched";
        public bool CanStrike(in SubjectRef mother, in SubjectRef target, string definitionId, long tick) => Clear;
        public ActionExecutionId AllocateStrike(in SubjectRef mother) => new(mother, ++Execution);
        public MeleeAdmission SubmitStrike(in MeleeIntent intent)
        {
            Attacks.Add(intent);
            return MeleeAdmission.Accepted;
        }
        public void CancelStrike(in ActionExecutionId execution, long tick) => Cancels++;

        public event Action<RoutineCheckIn> CheckInOpened { add { } remove { } }
        public event Action<RoutineCheckIn> CheckInMissed { add { } remove { } }
        public event Action<LearnedRoutine> RoutineLearned { add { } remove { } }
        public bool TryGetActivity(AgentId actor, out RoutineActivity activity)
        {
            activity = default;
            return false;
        }
        public void Step(AgentId actor, in RoutineTime time) { }
        public bool TryInterrupt(AgentId actor, string interruptionId) => true;
        public bool TryResume(AgentId actor, string interruptionId)
        {
            Resumes++;
            return true;
        }
        public bool AcknowledgeCheckIn(string checkInId, in ReportReceipt receipt) => false;
        public bool RecordLearning(in LearnedRoutine learning) => false;
    }
}
