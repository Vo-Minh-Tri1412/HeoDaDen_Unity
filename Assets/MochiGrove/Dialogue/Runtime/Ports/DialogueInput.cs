using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Dialogue.Runtime.Ports
{
    public readonly struct DialogueInput
    {
        public ActionExecutionId Execution { get; }
        public SubjectRef Participant { get; }
        public long ViewRevision { get; }
        public DialogueInputKind Kind { get; }
        public string ChoiceId { get; }

        public DialogueInput(ActionExecutionId execution, SubjectRef participant, long viewRevision, DialogueInputKind kind, string choiceId)
        {
            Execution = execution;
            Participant = participant;
            ViewRevision = viewRevision;
            Kind = kind;
            ChoiceId = choiceId;
        }
    }
}
