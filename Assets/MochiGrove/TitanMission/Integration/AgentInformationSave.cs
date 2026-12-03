using System;
using System.IO;
using System.Linq;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class AgentInformationSave
    {
        public int commandVersion, deliveryVersion;
        public long commandTick, deliveryTick;
        public AgentCasualtySave[] deaths;
        public AgentCasualtyProofSave[] casualtyProof;
        public AgentEvidenceSave[] sightings;
        public AgentReceiptSave[] acceptedReceipts, delivered;
        public RoutineCheckInSave[] missedCheckIns;
        public AgentEscapeSave[] escapes;
        public AgentSearchOrderSave[] orders;
        public AgentSearchEventSave[] searchEvents;
        public AgentReportSave[] reports;
        public AgentPendingDeliverySave[] inTransit;
        public string[] usedDeliveryIds, unreportedBodies, legacySightings;

        internal AgentInformationSave(AgentCommandSnapshot command, ReportDeliverySnapshot delivery, string[] unreportedBodies)
        {
            commandVersion = command.Version;
            commandTick = command.SteppedThrough;
            deaths = Array.ConvertAll(command.Deaths, value => new AgentCasualtySave(value));
            casualtyProof = Array.ConvertAll(command.CasualtyProof, value => new AgentCasualtyProofSave(value));
            sightings = Array.ConvertAll(command.FirsthandSightings, value => new AgentEvidenceSave(value));
            acceptedReceipts = Array.ConvertAll(command.Receipts, value => new AgentReceiptSave(value.Receipt, value.NodeId));
            missedCheckIns = Array.ConvertAll(command.MissedCheckIns, value => new RoutineCheckInSave(value));
            escapes = Array.ConvertAll(command.SecureEscapes, value => new AgentEscapeSave(value));
            orders = Array.ConvertAll(command.Orders, value => new AgentSearchOrderSave(value));
            searchEvents = Array.ConvertAll(command.PendingEvents, value => new AgentSearchEventSave(value));
            deliveryVersion = delivery.Version;
            deliveryTick = delivery.SteppedThrough;
            reports = Array.ConvertAll(delivery.Reports, value => new AgentReportSave(value));
            inTransit = Array.ConvertAll(delivery.Pending, value => new AgentPendingDeliverySave(value));
            delivered = Array.ConvertAll(delivery.Receipts, value => new AgentReceiptSave(value));
            usedDeliveryIds = delivery.UsedDeliveryIds;
            this.unreportedBodies = unreportedBodies;
        }

        internal AgentCommandSnapshot ToCommand() => new()
        {
            Version = commandVersion,
            SteppedThrough = commandTick,
            Deaths = Array.ConvertAll(deaths, value => value.ToCasualty()),
            CasualtyProof = Array.ConvertAll(casualtyProof, value => value.ToObservation()),
            FirsthandSightings = Array.ConvertAll(sightings, value => value.ToEvidence()),
            Receipts = Array.ConvertAll(acceptedReceipts, value => (value.commandNode, value.ToReceipt())),
            MissedCheckIns = Array.ConvertAll(missedCheckIns, value => value.ToCheckIn()),
            SecureEscapes = Array.ConvertAll(escapes, value => value.ToEscape()),
            Orders = Array.ConvertAll(orders, value => value.ToOrder()),
            PendingEvents = Array.ConvertAll(searchEvents, value => value.ToEvent())
        };

        internal ReportDeliverySnapshot ToDelivery() => new()
        {
            Version = deliveryVersion,
            SteppedThrough = deliveryTick,
            Reports = Array.ConvertAll(reports, value => value.ToReport()),
            Pending = Array.ConvertAll(inTransit, value => value.ToTransit()),
            Receipts = Array.ConvertAll(delivered, value => value.ToReceipt()),
            UsedDeliveryIds = usedDeliveryIds
        };

        internal void ValidateClock(long tick)
        {
            if (commandVersion > AgentCommandSnapshot.CurrentVersion || deliveryVersion > ReportDeliverySnapshot.CurrentVersion)
                throw new NotSupportedException("Unsupported information checkpoint version.");
            if (commandVersion != AgentCommandSnapshot.CurrentVersion || deliveryVersion != ReportDeliverySnapshot.CurrentVersion)
                throw new InvalidDataException("Unsupported information checkpoint.");
            if (commandTick < -1 || commandTick > tick || deliveryTick < -1 || deliveryTick > tick ||
                deaths == null || deaths.Any(value => value.tick > tick) ||
                casualtyProof == null || casualtyProof.Any(value => value.evidence.observed > tick) ||
                sightings == null || sightings.Any(value => value.observed > tick) ||
                acceptedReceipts == null || acceptedReceipts.Any(value => value.received > tick) ||
                missedCheckIns == null || missedCheckIns.Any(value => value == null || value.missed > tick) ||
                escapes == null || escapes.Any(value => value.tick > tick) || orders == null ||
                searchEvents == null || reports == null || reports.Any(value => value.created > tick) ||
                inTransit == null || inTransit.Any(value => value.delivery.queued > tick || value.receiveFrom < -1) ||
                delivered == null || delivered.Any(value => value.received > tick) || usedDeliveryIds == null ||
                unreportedBodies == null || legacySightings == null)
                throw new InvalidDataException("Invalid information checkpoint history.");
        }
    }
}
