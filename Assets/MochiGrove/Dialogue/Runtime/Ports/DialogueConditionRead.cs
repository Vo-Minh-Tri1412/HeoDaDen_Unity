using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Dialogue.Runtime.Definitions;

namespace MochiGrove.Dialogue.Runtime.Ports
{
    public readonly struct DialogueConditionRead
    {
        public DialoguePredicate Predicate { get; }
        public string OperandId { get; }
        public SubjectRef Subject { get; }
        public SubjectRef? Other { get; }
        public long Tick { get; }

        public DialogueConditionRead(DialoguePredicate predicate, string operandId, SubjectRef subject, SubjectRef? other, long tick)
        {
            Predicate = predicate;
            OperandId = operandId;
            Subject = subject;
            Other = other;
            Tick = tick;
        }
    }
}
