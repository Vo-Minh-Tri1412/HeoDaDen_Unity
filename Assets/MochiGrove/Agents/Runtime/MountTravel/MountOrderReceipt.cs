using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.MountTravel
{
    public readonly struct MountOrderReceipt
    {
        public readonly ActionExecutionId Execution;
        public readonly SubjectRef Horse;
        public readonly long Tick;
        public readonly RideOrder Order;
        public readonly AgentWorldPoint? Waypoint;

        public MountOrderReceipt(ActionExecutionId execution, SubjectRef horse, long tick, RideOrder order,
            AgentWorldPoint? waypoint) => (Execution, Horse, Tick, Order, Waypoint) =
            (execution, horse, tick, order, waypoint);

        internal bool Matches(in MountOrderReceipt other) =>
            Horse.Equals(other.Horse) && Tick == other.Tick && Order == other.Order &&
            Waypoint.HasValue == other.Waypoint.HasValue &&
            (!Waypoint.HasValue || Waypoint.Value.RegionId == other.Waypoint.Value.RegionId &&
                Waypoint.Value.Position.Equals(other.Waypoint.Value.Position));
    }
}
