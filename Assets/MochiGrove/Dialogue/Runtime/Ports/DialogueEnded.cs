using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Dialogue.Runtime.Ports
{
    public readonly struct DialogueEnded
    {
        public ActionExecutionId Execution { get; }
        public string DialogueId { get; }
        public DialogueStop Reason { get; }
        public long Tick { get; }

        public DialogueEnded(ActionExecutionId execution, string dialogueId, DialogueStop reason, long tick)
        {
            Execution = execution;
            DialogueId = dialogueId;
            Reason = reason;
            Tick = tick;
        }
    }
}
