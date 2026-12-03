namespace MochiGrove.Agents.Runtime.EggCondition
{
    public readonly struct EggMoved
    {
        public readonly EggMoveReceipt Receipt;
        public readonly AgentWorldPoint Origin, Location;

        public EggMoved(in EggMoveReceipt receipt, in AgentWorldPoint origin, in AgentWorldPoint location) =>
            (Receipt, Origin, Location) = (receipt, origin, location);
    }
}
