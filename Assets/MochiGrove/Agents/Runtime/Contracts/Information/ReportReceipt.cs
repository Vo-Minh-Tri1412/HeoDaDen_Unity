namespace MochiGrove.Agents.Runtime
{
    public readonly struct ReportReceipt
    {
        public ReportDelivery Delivery { get; }
        public long ReceivedTick { get; }

        public ReportReceipt(ReportDelivery delivery, long receivedTick)
        {
            Delivery = delivery;
            ReceivedTick = receivedTick;
        }
    }
}
