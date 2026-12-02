namespace MochiGrove.Agents.Runtime
{
    public sealed class ReportDeliverySnapshot
    {
        public const int CurrentVersion = 1;
        public int Version { get; set; } = CurrentVersion;
        public long SteppedThrough { get; set; }
        public AgentReport[] Reports { get; set; }
        public ReportTransit[] Pending { get; set; }
        public ReportReceipt[] Receipts { get; set; }
        public string[] UsedDeliveryIds { get; set; }
    }
}
