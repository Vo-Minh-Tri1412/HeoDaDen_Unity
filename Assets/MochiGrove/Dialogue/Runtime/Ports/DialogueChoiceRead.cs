namespace MochiGrove.Dialogue.Runtime.Ports
{
    public readonly struct DialogueChoiceRead
    {
        public string ChoiceId { get; }
        public string TextKey { get; }

        public DialogueChoiceRead(string choiceId, string textKey)
        {
            ChoiceId = choiceId;
            TextKey = textKey;
        }
    }
}
