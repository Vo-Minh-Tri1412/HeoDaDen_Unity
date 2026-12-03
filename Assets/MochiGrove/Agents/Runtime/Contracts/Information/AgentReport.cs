namespace MochiGrove.Agents.Runtime
{
    /// <summary>Information owns the admitted immutable report used by transit, receipt, and knowledge readers.</summary>
    public readonly struct AgentReport
    {
        public string ReportId { get; }
        public AgentId OriginalObserver { get; }
        public AgentEvidence? Evidence { get; }
        public AgentEncounter? Encounter { get; }
        public string CheckInId { get; }
        public long CreatedTick { get; }
        public long ExpiresTick { get; }
        public CompanionNotice? Notice { get; }

        public AgentReport(string reportId, AgentId originalObserver, AgentEvidence? evidence,
            AgentEncounter? encounter, string checkInId, long createdTick, long expiresTick)
            : this(reportId, originalObserver, evidence, encounter, checkInId, createdTick, expiresTick, null)
        {
        }

        public AgentReport(string reportId, AgentId originalObserver, AgentEvidence? evidence,
            AgentEncounter? encounter, string checkInId, long createdTick, long expiresTick, CompanionNotice? notice)
        {
            ReportId = reportId;
            OriginalObserver = originalObserver;
            Evidence = evidence;
            Encounter = encounter;
            CheckInId = checkInId;
            CreatedTick = createdTick;
            ExpiresTick = expiresTick;
            Notice = notice;
        }
    }
}
