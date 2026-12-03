namespace MochiGrove.PlayerMap.Runtime
{
    /// <summary>A candidate signal for C04 sight sampling of the player. C04 decides whether it was perceived.</summary>
    public readonly struct ActingSightSignal
    {
        public readonly string SignalId, QualifierId;
        public readonly long StartTick, EndTick;

        internal ActingSightSignal(string signalId, string qualifierId, long startTick, long endTick) =>
            (SignalId, QualifierId, StartTick, EndTick) = (signalId, qualifierId, startTick, endTick);
    }
}
