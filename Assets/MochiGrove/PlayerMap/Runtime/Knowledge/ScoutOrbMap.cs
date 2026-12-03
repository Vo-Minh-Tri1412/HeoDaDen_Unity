using System;

namespace MochiGrove.PlayerMap.Runtime.Knowledge
{
    /// <summary>Displays flight telemetry. Arrival changes only when the Information owner commits delivery.</summary>
    public sealed class ScoutOrbMap
    {
        private readonly string attemptId, playerId, companionId;

        public ScoutOrbMap(string attemptId, string playerId, string companionId)
        {
            if (string.IsNullOrWhiteSpace(attemptId) || string.IsNullOrWhiteSpace(playerId) ||
                string.IsNullOrWhiteSpace(companionId) || playerId == companionId)
                throw new ArgumentException("An orb map requires one attempt and two distinct participants.");
            this.attemptId = attemptId;
            this.playerId = playerId;
            this.companionId = companionId;
        }

        public bool TryProject(in ScoutOrbPacket packet, long tick, KnowledgeMapFilter filter,
            out ScoutOrbPacketView view)
        {
            view = default;
            bool outgoing = packet.SenderId == playerId && packet.RecipientId == companionId;
            bool incoming = packet.SenderId == companionId && packet.RecipientId == playerId;
            if (!filter.ShowPackets || !filter.Includes(MapAffiliation.Ally, KnowledgeSource.DeliveredReport) ||
                (!incoming && !outgoing) || packet.AttemptId != attemptId ||
                string.IsNullOrWhiteSpace(packet.ReportId) || packet.SentTick < 0 ||
                packet.StatusTick < packet.SentTick || packet.StatusTick > tick ||
                packet.EstimatedArrivalTick < packet.SentTick ||
                packet.DisclosedCarrierPosition?.IsValid == false ||
                !Enum.IsDefined(typeof(ScoutOrbPacketStatus), packet.Status))
                return false;

            long? remaining = packet.Status == ScoutOrbPacketStatus.InTransit &&
                packet.EstimatedArrivalTick is long arrival ? Math.Max(0, arrival - tick) : null;
            long? delivered = packet.Status == ScoutOrbPacketStatus.Delivered ? packet.StatusTick : null;
            view = new ScoutOrbPacketView(packet.ReportId, packet.Status, outgoing, packet.DisclosedCarrierPosition,
                remaining, delivered);
            return true;
        }
    }
}
