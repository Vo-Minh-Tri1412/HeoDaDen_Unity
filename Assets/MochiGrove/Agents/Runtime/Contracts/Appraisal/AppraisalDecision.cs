namespace MochiGrove.Agents.Runtime
{
    public readonly struct AppraisalDecision
    {
        public AgentAttitude Attitude { get; }
        public string IntentId { get; }
        public string DialogueHookId { get; }

        public AppraisalDecision(AgentAttitude attitude, string intentId, string dialogueHookId)
        {
            Attitude = attitude;
            IntentId = intentId;
            DialogueHookId = dialogueHookId;
        }
    }
}
