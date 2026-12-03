namespace MochiGrove.Agents.Runtime.TitanBehaviour
{
    public readonly struct TitanWitnessFact
    {
        public readonly TitanWitnessKind Kind;
        public readonly AgentEvidence Evidence;
        public readonly string DeliveryId;
        public readonly AgentId Recipient;
        public readonly long Tick;

        public TitanWitnessFact(TitanWitnessKind kind, in AgentEvidence evidence, string deliveryId,
            AgentId recipient, long tick) =>
            (Kind, Evidence, DeliveryId, Recipient, Tick) = (kind, evidence, deliveryId, recipient, tick);
    }
}
