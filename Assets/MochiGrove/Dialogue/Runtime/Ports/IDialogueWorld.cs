using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Dialogue.Runtime.Ports
{
    /// <summary>The host supplies current, observer-qualified readings on the simulation thread.</summary>
    public interface IDialogueWorld
    {
        bool TryReadAccess(in SubjectRef speaker, in SubjectRef? listener, long tick, out DialogueAccessRead reading);
        DialogueTruth Evaluate(in DialogueConditionRead query);

        // Identity allocation has no participation or UI side effects, including for barks and invites.
        bool TryIssueExecution(in SubjectRef initiator, out ActionExecutionId execution);

        // Acquire both participants in stable SubjectRef order, then focus if required. Roll back on failure.
        bool TryAcquire(in ActionExecutionId execution, in SubjectRef initiator, in SubjectRef partner);
        bool Owns(in ActionExecutionId execution);
        void Release(in ActionExecutionId execution);

        // The owner validates Command/roles at commit and returns a listener-qualified reason key.
        // A successful shop transfer takes focus atomically; Release only releases leases still owned here.
        DialogueHandoffResult TryHandoff(in DialogueHandoff request, out string reasonTextKey);
    }
}
