namespace MochiGrove.PlayerFoundation.Contracts
{
    public readonly struct OutcomeWitness
    {
        public string Id { get; }
        public string Label { get; }
        public string Role { get; }
        public int People { get; }
        public double SeenAt { get; }
        public double EscapedAt { get; }
        public double ArrivedAt { get; }
        public double ReportedAt { get; }
        public double DiedAt { get; }
        public double BodyFoundAt { get; }
        public string BodyFoundBy { get; }

        public OutcomeWitness(string id, string label, string role, int people, double seenAt, double escapedAt,
            double arrivedAt, double reportedAt, double diedAt, double bodyFoundAt, string bodyFoundBy)
        {
            Id = id;
            Label = label;
            Role = role;
            People = people;
            SeenAt = seenAt;
            EscapedAt = escapedAt;
            ArrivedAt = arrivedAt;
            ReportedAt = reportedAt;
            DiedAt = diedAt;
            BodyFoundAt = bodyFoundAt;
            BodyFoundBy = bodyFoundBy;
        }
    }
}
