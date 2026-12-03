namespace MochiGrove.Dialogue.Runtime.Ports
{
    public readonly struct DialogueRepeatRead
    {
        public string DialogueId { get; }
        public string SpeakerAgentId { get; }
        public string ListenerAgentId { get; }
        public long NextEligibleTick { get; }
        public bool CompletedOnce { get; }

        public DialogueRepeatRead(string dialogueId, string speakerAgentId, string listenerAgentId, long nextEligibleTick, bool completedOnce)
        {
            DialogueId = dialogueId;
            SpeakerAgentId = speakerAgentId;
            ListenerAgentId = listenerAgentId;
            NextEligibleTick = nextEligibleTick;
            CompletedOnce = completedOnce;
        }
    }
}
