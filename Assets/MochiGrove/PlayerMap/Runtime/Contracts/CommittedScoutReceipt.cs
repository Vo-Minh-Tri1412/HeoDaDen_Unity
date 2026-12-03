namespace MochiGrove.PlayerMap.Runtime
{
    /// <summary>Receipt already committed by C06. ReportId stays stable across channel changes and relays.</summary>
    public readonly struct CommittedScoutReceipt
    {
        public readonly string AttemptId, ReportId, RecipientId;
        public readonly bool IsScoutPurpose;
        public readonly long ReceivedTick;

        public CommittedScoutReceipt(string attemptId, string reportId, string recipientId, bool isScoutPurpose,
            long receivedTick) =>
            (AttemptId, ReportId, RecipientId, IsScoutPurpose, ReceivedTick) =
            (attemptId, reportId, recipientId, isScoutPurpose, receivedTick);
    }
}
