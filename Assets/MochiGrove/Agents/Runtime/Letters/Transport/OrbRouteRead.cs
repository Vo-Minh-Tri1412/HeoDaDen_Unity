namespace MochiGrove.Agents.Runtime.Letters.Transport
{
    public readonly struct OrbRouteRead
    {
        public readonly OrbRouteStatus Status;
        public readonly AgentWorldPoint Origin, NextWaypoint, Recipient;
        public readonly double RemainingMeters;
        public readonly bool CanReceive;

        // RemainingMeters is the verified route distance to the valid receipt radius.
        public OrbRouteRead(OrbRouteStatus status, AgentWorldPoint origin = default, AgentWorldPoint nextWaypoint = default,
            AgentWorldPoint recipient = default, double remainingMeters = 0, bool canReceive = false) =>
            (Status, Origin, NextWaypoint, Recipient, RemainingMeters, CanReceive) =
            (status, origin, nextWaypoint, recipient, remainingMeters, canReceive);
    }
}
