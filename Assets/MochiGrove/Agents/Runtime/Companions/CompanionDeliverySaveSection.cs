using System;
using System.Linq;

namespace MochiGrove.Agents.Runtime.Companions
{
    [Serializable]
    public sealed class CompanionDeliverySaveSection
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public long steppedThrough;
        public CompanionReportSave[] reports;
        public CompanionDeliverySave[] pending, receipts;
        public string[] usedIds;

        public CompanionDeliverySaveSection(ReportDeliverySnapshot snapshot)
        {
            if (snapshot == null || snapshot.Version != ReportDeliverySnapshot.CurrentVersion)
                throw new ArgumentException("Invalid delivery snapshot.", nameof(snapshot));
            steppedThrough = snapshot.SteppedThrough;
            reports = Array.ConvertAll(snapshot.Reports, report => new CompanionReportSave(report));
            pending = Array.ConvertAll(snapshot.Pending,
                transit => new CompanionDeliverySave(transit.Delivery, transit.ReceiveFromTick, null));
            receipts = Array.ConvertAll(snapshot.Receipts,
                receipt => new CompanionDeliverySave(receipt.Delivery, null, receipt.ReceivedTick));
            usedIds = (string[])snapshot.UsedDeliveryIds.Clone();
        }

        public ReportDeliverySnapshot Read(long checkpointTick)
        {
            if (version != CurrentVersion || steppedThrough < -1 || steppedThrough > checkpointTick ||
                reports == null || pending == null || receipts == null || usedIds == null ||
                Array.Exists(reports, value => value == null || value.created > checkpointTick) ||
                Array.Exists(pending, value => value == null || value.queued > checkpointTick ||
                    value.receiveFrom < -1 || value.received != -1) ||
                Array.Exists(receipts, value => value == null || value.queued > checkpointTick ||
                    value.received < 0 || value.received > checkpointTick || value.receiveFrom != -1))
                throw new ArgumentException("Invalid companion delivery section.");

            var values = Array.ConvertAll(reports, value => value.Read());
            var lookup = values.ToDictionary(value => value.ReportId, StringComparer.Ordinal);
            return new ReportDeliverySnapshot
            {
                SteppedThrough = steppedThrough,
                Reports = values,
                Pending = Array.ConvertAll(pending, value =>
                    new ReportTransit(value.Read(lookup), value.receiveFrom < 0 ? null : value.receiveFrom)),
                Receipts = Array.ConvertAll(receipts, value => new ReportReceipt(value.Read(lookup), value.received)),
                UsedDeliveryIds = (string[])usedIds.Clone()
            };
        }
    }
}
