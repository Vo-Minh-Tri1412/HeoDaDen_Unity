namespace MochiGrove.Agents.Runtime
{
    /// <summary>Retained fact for checkpoint mapping. A receipt preserves its original observer and delivery chain.</summary>
    public readonly struct EncounterMemoryRecord
    {
        public AgentId Holder { get; }
        public AgentEncounter Encounter { get; }
        public ReportReceipt? Receipt { get; }

        internal long KnownSinceTick => Receipt?.ReceivedTick ?? Encounter.ObservedTick;

        internal EncounterMemoryRecord(AgentId holder, in AgentEncounter encounter, ReportReceipt? receipt)
        {
            Holder = holder;
            Encounter = encounter;
            Receipt = receipt;
        }
    }
}
