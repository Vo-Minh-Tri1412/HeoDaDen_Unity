using MochiGrove.Dialogue.Runtime.Definitions;
using MochiGrove.Dialogue.Runtime.Ports;

namespace MochiGrove.Dialogue.Runtime
{
    internal sealed class PendingDialogueHook
    {
        internal readonly DialogueHook Hook;
        internal readonly DialogueHookDefinition Binding;
        internal readonly long Deadline;
        internal DialogueDefinition Candidate;
        internal int Priority;

        internal PendingDialogueHook(in DialogueHook hook, DialogueHookDefinition binding)
        {
            Hook = hook;
            Binding = binding;
            Deadline = System.Math.Min(hook.ExpiresTick,
                DialogueCatalog.Until(hook.RaisedTick, DialogueCatalog.Ticks(binding.TtlSeconds)));
        }

        internal bool Matches(in DialogueHook hook) => Hook.HookId == hook.HookId &&
            Hook.Partner.Equals(hook.Partner) && Hook.RaisedTick == hook.RaisedTick &&
            Hook.ExpiresTick == hook.ExpiresTick && Hook.ExistingSpeechTrace == hook.ExistingSpeechTrace;

        internal static int Compare(PendingDialogueHook left, PendingDialogueHook right)
        {
            int byPriority = right.Priority.CompareTo(left.Priority);
            if (byPriority != 0)
                return byPriority;
            int byTick = left.Hook.RaisedTick.CompareTo(right.Hook.RaisedTick);
            if (byTick != 0)
                return byTick;
            int byOccurrence = string.CompareOrdinal(left.Hook.OccurrenceId, right.Hook.OccurrenceId);
            if (byOccurrence != 0)
                return byOccurrence;
            int bySource = string.CompareOrdinal(left.Hook.SourceKindId, right.Hook.SourceKindId);
            if (bySource != 0)
                return bySource;
            int byAgent = string.CompareOrdinal(left.Hook.Initiator.InstanceId, right.Hook.Initiator.InstanceId);
            return byAgent != 0 ? byAgent : left.Hook.Initiator.Generation.CompareTo(right.Hook.Initiator.Generation);
        }
    }
}
