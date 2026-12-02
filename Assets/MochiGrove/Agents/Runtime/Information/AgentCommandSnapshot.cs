namespace MochiGrove.Agents.Runtime
{
    public sealed class AgentCommandSnapshot
    {
        public const int CurrentVersion = 1;
        public int Version { get; set; } = CurrentVersion;
        public long SteppedThrough { get; set; }
        public CasualtyFact[] Deaths { get; set; }
        public CasualtyObservation[] CasualtyProof { get; set; }
        public AgentEvidence[] FirsthandSightings { get; set; }
        public (string NodeId, ReportReceipt Receipt)[] Receipts { get; set; }
        public RoutineCheckIn[] MissedCheckIns { get; set; }
        public SecureEscapeFact[] SecureEscapes { get; set; }
        public SearchOrder[] Orders { get; set; }
        public (long Tick, string Id, bool Deploy)[] PendingEvents { get; set; }
    }
}
