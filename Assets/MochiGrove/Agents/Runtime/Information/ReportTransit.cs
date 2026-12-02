namespace MochiGrove.Agents.Runtime
{
    public readonly struct ReportTransit
    {
        public ReportDelivery Delivery { get; }
        public long? ReceiveFromTick { get; }

        public ReportTransit(in ReportDelivery delivery, long? receiveFromTick)
        {
            Delivery = delivery;
            ReceiveFromTick = receiveFromTick;
        }
    }
}
