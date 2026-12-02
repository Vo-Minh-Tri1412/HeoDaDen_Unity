namespace MochiGrove.Agents.Runtime
{
    public readonly struct RoutineCheckInRecord
    {
        public RoutineCheckIn CheckIn { get; }
        public AgentId Receiver { get; }
        public long StartsOnWorldDay { get; }
        public long OpenedTick { get; }
        public string DeliveryId { get; }
        public long? ReceivedTick { get; }

        public RoutineCheckInRecord(in RoutineCheckIn checkIn, AgentId receiver, long startsOnWorldDay, long openedTick,
            string deliveryId, long? receivedTick)
        {
            CheckIn = checkIn;
            Receiver = receiver;
            StartsOnWorldDay = startsOnWorldDay;
            OpenedTick = openedTick;
            DeliveryId = deliveryId;
            ReceivedTick = receivedTick;
        }
    }
}
