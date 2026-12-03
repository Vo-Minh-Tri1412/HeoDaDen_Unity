using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Dialogue.Runtime.Ports
{
    public readonly struct DialogueViewRead
    {
        public ActionExecutionId Execution { get; }
        public long Revision { get; }
        public DialogueViewPhase Phase { get; }
        public SubjectRef? Speaker { get; }
        public SubjectRef? Partner { get; }
        public string TextKey { get; }
        public string ReasonTextKey { get; }
        public long ExpiresTick { get; }

        public DialogueViewRead(ActionExecutionId execution, long revision, DialogueViewPhase phase, SubjectRef? speaker, SubjectRef? partner, string textKey, string reasonTextKey, long expiresTick)
        {
            Execution = execution;
            Revision = revision;
            Phase = phase;
            Speaker = speaker;
            Partner = partner;
            TextKey = textKey;
            ReasonTextKey = reasonTextKey;
            ExpiresTick = expiresTick;
        }
    }
}
