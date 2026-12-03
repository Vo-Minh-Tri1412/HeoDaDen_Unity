using System;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>Information owns report transit and receipts for Command, Schedule, Memory, and player knowledge.</summary>
    public interface IReportDelivery
    {
        event Action<ReportReceipt> Received;
        bool TryQueue(in ReportDelivery delivery);
        bool TryCancel(string deliveryId);
        void Step(long tick);
        bool TryGetReceipt(string reportId, AgentId recipient, out ReportReceipt receipt);

        /// <summary>Legacy delivery writers reject replacement and retain the existing transit.</summary>
        bool TryReplacePending(string pendingDeliveryId, in ReportDelivery replacement, long tick) => false;
    }
}
