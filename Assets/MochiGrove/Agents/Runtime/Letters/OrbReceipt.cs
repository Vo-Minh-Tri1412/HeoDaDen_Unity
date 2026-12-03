namespace MochiGrove.Agents.Runtime.Letters
{
    /// <summary>Attempt and incarnation-aware projection of a committed C06 receipt.</summary>
    public readonly struct OrbReceipt
    {
        public readonly OrbMessageRef Message;
        public readonly string DeliveryId;
        public readonly long SentTick, ReceivedTick;

        public OrbReceipt(OrbMessageRef message, string deliveryId, long sentTick, long receivedTick) =>
            (Message, DeliveryId, SentTick, ReceivedTick) = (message, deliveryId, sentTick, receivedTick);
    }
}
