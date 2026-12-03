namespace MochiGrove.PlayerMap.Runtime.Knowledge
{
    public readonly struct ScoutOrbPacketView
    {
        public readonly string ReportId;
        public readonly ScoutOrbPacketStatus Status;
        public readonly bool Outgoing;
        public readonly KnownArea? Position;
        public readonly long? RemainingTicks, DeliveredTick;

        public MapAffiliation Affiliation => MapAffiliation.Ally;
        public MapIcon Icon => MapIcon.Packet;

        internal ScoutOrbPacketView(string reportId, ScoutOrbPacketStatus status, bool outgoing, KnownArea? position,
            long? remainingTicks, long? deliveredTick) =>
            (ReportId, Status, Outgoing, Position, RemainingTicks, DeliveredTick) =
            (reportId, status, outgoing, position, remainingTicks, deliveredTick);
    }
}
