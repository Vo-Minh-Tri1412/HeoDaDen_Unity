namespace MochiGrove.Agents.Runtime.Wanted
{
    public readonly struct PostKnowledgeIcon
    {
        public WantedCertainty Certainty { get; }
        public PostIntel? Source { get; }
        public PostIntel? Corroboration { get; }

        internal PostKnowledgeIcon(WantedCertainty certainty, PostIntel source, PostIntel? corroboration = null)
        {
            Certainty = certainty;
            Source = source;
            Corroboration = corroboration;
        }
    }
}
