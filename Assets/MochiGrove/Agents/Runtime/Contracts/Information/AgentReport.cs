namespace MochiGrove.Agents.Runtime
{
    public readonly struct AgentReport
    {
        public string ReportId { get; }
        public AgentId OriginalObserver { get; }
        public AgentEvidence? Evidence { get; }
        public AgentEncounter? Encounter { get; }
        public string CheckInId { get; }
        public long CreatedTick { get; }
        public long ExpiresTick { get; }

        public AgentReport(string reportId, AgentId originalObserver, AgentEvidence? evidence,
            AgentEncounter? encounter, string checkInId, long createdTick, long expiresTick)
        {
            ReportId = reportId;
            OriginalObserver = originalObserver;
            Evidence = evidence;
            Encounter = encounter;
            CheckInId = checkInId;
            CreatedTick = createdTick;
            ExpiresTick = expiresTick;
        }
    }
}
