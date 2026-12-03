namespace MochiGrove.Agents.Runtime.Companions
{
    // ContactKey is a qualified shared identity or a key scoped to one observer's continuous episode.
    public readonly struct CompanionGuardContact
    {
        public readonly int Segment;
        public readonly string ContactKey;
        public readonly AgentId Knower;
        public readonly long ObservedTick, KnownSinceTick;
        public readonly float Confidence;

        public CompanionGuardContact(int segment, string contactKey, AgentId knower,
            long observedTick, long knownSinceTick, float confidence)
        {
            Segment = segment;
            ContactKey = contactKey;
            Knower = knower;
            ObservedTick = observedTick;
            KnownSinceTick = knownSinceTick;
            Confidence = confidence;
        }
    }
}
