namespace MochiGrove.Agents.Runtime
{
    internal sealed class RoutineCheckInState
    {
        internal RoutineCheckIn Fact;
        internal readonly AgentId Receiver;
        internal readonly long StartsOnWorldDay;
        internal readonly long OpenedTick;
        internal string DeliveryId;
        internal long? ReceivedTick;

        internal RoutineCheckInState(in RoutineCheckIn fact, AgentId receiver, long startsOnWorldDay, long openedTick)
        {
            Fact = fact;
            Receiver = receiver;
            StartsOnWorldDay = startsOnWorldDay;
            OpenedTick = openedTick;
        }
    }
}
