namespace MochiGrove.Agents.Runtime.Letters.Transport
{
    public readonly struct OrbTransitRead
    {
        public readonly OrbMessageRef Message;
        public readonly string DeliveryId, LossReason;
        public readonly OrbTransitStatus Status;
        public readonly long StatusTick;
        public readonly long? SentTick, EstimatedArrivalTick;
        public readonly AgentWorldPoint? DisclosedPosition;

        internal OrbTransitRead(OrbMessageRef message, string deliveryId, string lossReason, OrbTransitStatus status,
            long statusTick, long? sentTick, long? eta, AgentWorldPoint? point) =>
            (Message, DeliveryId, LossReason, Status, StatusTick, SentTick, EstimatedArrivalTick, DisclosedPosition) =
            (message, deliveryId, lossReason, status, statusTick, sentTick, eta, point);
    }
}
