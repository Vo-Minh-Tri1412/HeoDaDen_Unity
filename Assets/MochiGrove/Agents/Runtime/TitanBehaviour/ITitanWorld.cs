using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;

namespace MochiGrove.Agents.Runtime.TitanBehaviour
{
    public interface ITitanWorld
    {
        bool HasCapability(in SubjectRef mother, string capabilityId);
        bool PartUsable(in SubjectRef mother, string partId);
        bool Carries(in SubjectRef mother, Guid egg);
        bool CanExecute(in SubjectRef mother, in TitanDecision decision, long tick);
        bool MatchesEggScent(in SubjectRef mother, Guid egg, in AgentEvidence evidence);

        // Use only a directly observed target and current geometry for attack admission.
        bool CanStrike(in SubjectRef mother, in SubjectRef target, string definitionId, long tick);
        ActionExecutionId AllocateStrike(in SubjectRef mother);
        MeleeAdmission SubmitStrike(in MeleeIntent intent);
        void CancelStrike(in ActionExecutionId execution, long tick);
    }
}
