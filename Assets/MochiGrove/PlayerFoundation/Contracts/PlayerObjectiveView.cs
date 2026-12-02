namespace MochiGrove.PlayerFoundation.Contracts
{
    public readonly struct PlayerObjectiveView
    {
        public string Id { get; }
        public string Title { get; }
        public string Text { get; }
        public bool Complete { get; }
        public bool Optional { get; }

        public PlayerObjectiveView(string id, string title, string text, bool complete, bool optional)
        {
            Id = id;
            Title = title;
            Text = text;
            Complete = complete;
            Optional = optional;
        }
    }
}
