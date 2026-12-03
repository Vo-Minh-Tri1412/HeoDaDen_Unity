namespace MochiGrove.Agents.Runtime.TitanBehaviour
{
    public readonly struct TitanNestState
    {
        public readonly long DepositedAt, DepositRevision;

        public TitanNestState(long depositedAt, long depositRevision) =>
            (DepositedAt, DepositRevision) = (depositedAt, depositRevision);
    }
}
