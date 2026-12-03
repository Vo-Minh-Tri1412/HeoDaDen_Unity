namespace MochiGrove.Agents.Runtime.Companions
{
    public interface ICompanionReportWorld : IReportChannelWorld
    {
        bool IsCompanionChannel(string channelId);
        bool AllowsScoutReport(in ReportDelivery delivery);
        bool AllowsNotice(in ReportDelivery delivery);
        bool CanHandoff(in ReportDelivery replacement, long tick);
    }
}
