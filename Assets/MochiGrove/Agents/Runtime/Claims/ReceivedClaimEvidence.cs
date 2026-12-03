namespace MochiGrove.Agents.Runtime.Claims
{
    // Information binds the scope and occurrence tick to an authoritative world fact before calling these factories.
    public readonly struct ReceivedClaimEvidence
    {
        public AgentEvidence Observation { get; }
        public AgentId Recipient { get; }
        public AgentId Subject { get; }
        public string ReceiptId { get; }
        public string ScopeId { get; }
        public long OccurredTick { get; }
        public long ReceivedTick { get; }
        public bool IsValid => Recipient.IsValid;

        private ReceivedClaimEvidence(in AgentEvidence evidence, AgentId recipient, AgentId subject, string receiptId,
            string scopeId, long occurredTick, long receivedTick)
        {
            Observation = evidence;
            Recipient = recipient;
            Subject = subject;
            ReceiptId = receiptId;
            ScopeId = scopeId;
            OccurredTick = occurredTick;
            ReceivedTick = receivedTick;
        }

        public static bool TryObserve(in AgentEvidence evidence, AgentId subject, string scopeId, long occurredTick,
            out ReceivedClaimEvidence received)
        {
            received = default;
            if (!InformationReadings.IsObservation(evidence) || !Valid(evidence, subject, scopeId, occurredTick) ||
                (evidence.Channel & (StimulusChannel.Sight | StimulusChannel.Hearing)) == 0)
                return false;

            received = new ReceivedClaimEvidence(evidence, evidence.Observer, subject, evidence.ObservationId,
                scopeId, occurredTick, evidence.ObservedTick);
            return true;
        }

        public static bool TryReceive(in ReportReceipt receipt, AgentId subject, string scopeId, long occurredTick,
            out ReceivedClaimEvidence received)
        {
            received = default;
            var delivery = receipt.Delivery;
            var report = delivery.Report;
            if (report.Evidence is not AgentEvidence evidence || !AgentReportDelivery.ValidReport(report) ||
                !Valid(evidence, subject, scopeId, occurredTick) || !delivery.Recipient.IsValid || !delivery.Sender.IsValid ||
                !InformationReadings.HasId(delivery.DeliveryId) || !InformationReadings.HasId(delivery.ChannelId) ||
                report.CreatedTick > delivery.QueuedTick ||
                delivery.QueuedTick > receipt.ReceivedTick || receipt.ReceivedTick >= report.ExpiresTick)
                return false;

            received = new ReceivedClaimEvidence(evidence, delivery.Recipient, subject, delivery.DeliveryId, scopeId,
                occurredTick, receipt.ReceivedTick);
            return true;
        }

        private static bool Valid(in AgentEvidence evidence, AgentId subject, string scopeId, long occurredTick) =>
            InformationReadings.HasId(scopeId) && occurredTick >= 0 && occurredTick <= evidence.ObservedTick &&
            (!evidence.RecognizedSubject.IsValid || evidence.RecognizedSubject.Equals(subject));
    }
}
