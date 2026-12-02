using System;

namespace MochiGrove.Agents.Runtime
{
    public interface IReportDelivery
    {
        event Action<ReportReceipt> Received;
        bool TryQueue(in ReportDelivery delivery);
        bool TryCancel(string deliveryId);
        void Step(long tick);
    }
}
