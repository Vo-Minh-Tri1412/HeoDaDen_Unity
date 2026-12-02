namespace MochiGrove.Agents.Runtime
{
    public interface IReportChannelWorld
    {
        bool CanSend(in ReportDelivery delivery, ReportChannel channel, long tick);
        bool CanReceive(in ReportDelivery delivery, ReportChannel channel, long tick);
    }
}
