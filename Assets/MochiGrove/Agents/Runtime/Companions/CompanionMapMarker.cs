namespace MochiGrove.Agents.Runtime.Companions
{
    public readonly struct CompanionMapMarker
    {
        public readonly string ObservationId, KindId, SourceId;
        public readonly AgentId RecognizedSubject;
        public readonly AgentWorldPoint Location;
        public readonly float RadiusMeters;
        public readonly long ObservedTick, ReceivedTick;
        public readonly bool IsStale, HistoryOnly, IsRumor;
        public AgentWorldPoint? DisplayLocation => HistoryOnly ? null : Location;

        internal CompanionMapMarker(string id, string kind, string source, AgentId subject, AgentWorldPoint location,
            float radius, long observed, long received, bool stale, bool history, bool rumor)
        {
            ObservationId = id;
            KindId = kind;
            SourceId = source;
            RecognizedSubject = subject;
            Location = location;
            RadiusMeters = radius;
            ObservedTick = observed;
            ReceivedTick = received;
            IsStale = stale;
            HistoryOnly = history;
            IsRumor = rumor;
        }
    }
}
