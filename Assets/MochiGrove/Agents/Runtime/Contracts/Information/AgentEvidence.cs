namespace MochiGrove.Agents.Runtime
{
    public readonly struct AgentEvidence
    {
        public string ObservationId { get; }
        public AgentEvidenceKind Kind { get; }
        public string EvidenceTypeId { get; }
        public AgentId Observer { get; }
        public AgentId RecognizedSubject { get; }
        public AgentWorldPoint Location { get; }
        public float UncertaintyMeters { get; }
        public StimulusChannel Channel { get; }
        public float Confidence01 { get; }
        public long ObservedTick { get; }
        public long ExpiresTick { get; }

        public AgentEvidence(string observationId, AgentEvidenceKind kind, string evidenceTypeId, AgentId observer,
            AgentId recognizedSubject, AgentWorldPoint location, float uncertaintyMeters, StimulusChannel channel,
            float confidence01, long observedTick, long expiresTick)
        {
            ObservationId = observationId;
            Kind = kind;
            EvidenceTypeId = evidenceTypeId;
            Observer = observer;
            RecognizedSubject = recognizedSubject;
            Location = location;
            UncertaintyMeters = uncertaintyMeters;
            Channel = channel;
            Confidence01 = confidence01;
            ObservedTick = observedTick;
            ExpiresTick = expiresTick;
        }
    }
}
