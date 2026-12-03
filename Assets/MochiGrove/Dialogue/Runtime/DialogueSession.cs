using MochiGrove.Dialogue.Runtime.Definitions;
using MochiGrove.Dialogue.Runtime.Ports;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Dialogue.Runtime
{
    internal sealed class DialogueSession
    {
        internal readonly ActionExecutionId Execution;
        internal readonly DialogueHook Hook;
        internal readonly DialogueDefinition Definition;
        internal readonly long CooldownDeadline;
        internal bool Invited;
        internal bool Leased;
        internal bool Started;
        internal long Deadline;
        internal long Revision;
        internal long? GraceDeadline;
        internal DialogueNode Node;
        internal DialogueLineStarted? Voiced;
        internal long VoiceEnds;
        internal long CanAdvanceAt;
        internal int Options;
        internal string ReasonTextKey;

        internal DialogueSession(ActionExecutionId execution, in DialogueHook hook, DialogueDefinition definition,
            long tick, long deadline, bool invited)
        {
            Execution = execution;
            Hook = hook;
            Definition = definition;
            Invited = invited;
            Deadline = deadline;
            CooldownDeadline = DialogueCatalog.Until(tick, DialogueCatalog.Ticks(definition.CooldownSeconds));
        }

        internal bool Involves(in SubjectRef participant) => Hook.Initiator.Equals(participant) ||
            (Hook.Partner.HasValue && Hook.Partner.Value.Equals(participant));

        internal SubjectRef Resolve(DialogueRole role) =>
            role == DialogueRole.Initiator ? Hook.Initiator : Hook.Partner.Value;
    }
}
