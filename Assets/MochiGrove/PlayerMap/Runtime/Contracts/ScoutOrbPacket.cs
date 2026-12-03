namespace MochiGrove.PlayerMap.Runtime
{
    /// <summary>Authorized projection of one report's carrier state, supplied by the Information/orb owner.</summary>
    public readonly struct ScoutOrbPacket
    {
        public readonly string AttemptId, ReportId, SenderId, RecipientId;
        public readonly ScoutOrbPacketStatus Status;
        public readonly long SentTick, StatusTick;
        public readonly long? EstimatedArrivalTick;
        public readonly KnownArea? DisclosedCarrierPosition;

        public ScoutOrbPacket(string attemptId, string reportId, string senderId, string recipientId,
            ScoutOrbPacketStatus status, long sentTick, long statusTick, long? estimatedArrivalTick,
            KnownArea? disclosedCarrierPosition) =>
            (AttemptId, ReportId, SenderId, RecipientId, Status, SentTick, StatusTick,
                EstimatedArrivalTick, DisclosedCarrierPosition) =
            (attemptId, reportId, senderId, recipientId, status, sentTick, statusTick,
                estimatedArrivalTick, disclosedCarrierPosition);
    }
}
