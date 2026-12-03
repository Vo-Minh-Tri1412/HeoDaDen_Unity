using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Dialogue.Runtime.Ports
{
    public readonly struct DialogueHook
    {
        public string SourceKindId { get; }
        public string OccurrenceId { get; }
        public string HookId { get; }
        public SubjectRef Initiator { get; }
        public SubjectRef? Partner { get; }
        public long RaisedTick { get; }
        public long ExpiresTick { get; }
        public bool ExistingSpeechTrace { get; }

        public DialogueHook(string sourceKindId, string occurrenceId, string hookId, SubjectRef initiator,
            SubjectRef? partner, long raisedTick, long expiresTick, bool existingSpeechTrace = false)
        {
            SourceKindId = sourceKindId;
            OccurrenceId = occurrenceId;
            HookId = hookId;
            Initiator = initiator;
            Partner = partner;
            RaisedTick = raisedTick;
            ExpiresTick = expiresTick;
            ExistingSpeechTrace = existingSpeechTrace;
        }
    }
}
