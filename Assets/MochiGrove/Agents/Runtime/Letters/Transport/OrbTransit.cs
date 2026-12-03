namespace MochiGrove.Agents.Runtime.Letters.Transport
{
    internal sealed class OrbTransit
    {
        internal readonly OrbPayload Payload;
        internal readonly string DeliveryId;
        internal readonly long QueuedTick;
        internal OrbTransitStatus Status;
        internal long StatusTick;
        internal long? SentTick, Eta;
        internal AgentWorldPoint? Position;
        internal string LossReason;

        internal OrbTransit(OrbPayload payload, string deliveryId, long queuedTick) =>
            (Payload, DeliveryId, QueuedTick, StatusTick) = (payload, deliveryId, queuedTick, queuedTick);

        internal OrbTransit Fork() => (OrbTransit)MemberwiseClone();
    }
}
