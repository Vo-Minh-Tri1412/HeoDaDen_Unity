using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Dialogue.Runtime.Definitions;

namespace MochiGrove.Dialogue.Runtime.Ports
{
    public readonly struct DialogueHandoff
    {
        public ActionExecutionId Execution { get; }
        public string DialogueId { get; }
        public string ChoiceId { get; }
        public DialogueCommand Command { get; }
        public SubjectRef Sender { get; }
        public SubjectRef Recipient { get; }
        public SubjectRef Owner { get; }
        public long Tick { get; }

        public DialogueHandoff(ActionExecutionId execution, string dialogueId, string choiceId, DialogueCommand command, SubjectRef sender, SubjectRef recipient, SubjectRef owner, long tick)
        {
            Execution = execution;
            DialogueId = dialogueId;
            ChoiceId = choiceId;
            Command = command;
            Sender = sender;
            Recipient = recipient;
            Owner = owner;
            Tick = tick;
        }
    }
}
