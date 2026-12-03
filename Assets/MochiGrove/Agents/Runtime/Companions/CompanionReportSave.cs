using System;

namespace MochiGrove.Agents.Runtime.Companions
{
    [Serializable]
    public sealed class CompanionReportSave
    {
        public string id, observer, checkIn;
        public long created, expires;
        public bool hasEvidence, hasEncounter, hasNotice;
        public CompanionReportPayloadSave evidence, encounter, notice;

        internal CompanionReportSave(in AgentReport value)
        {
            id = value.ReportId;
            observer = value.OriginalObserver.Value;
            checkIn = value.CheckInId;
            created = value.CreatedTick;
            expires = value.ExpiresTick;
            if (value.Evidence is AgentEvidence actualEvidence)
            {
                hasEvidence = true;
                evidence = CompanionReportPayloadSave.From(actualEvidence);
            }
            if (value.Encounter is AgentEncounter actualEncounter)
            {
                hasEncounter = true;
                encounter = CompanionReportPayloadSave.From(actualEncounter);
            }
            if (value.Notice is CompanionNotice actualNotice)
            {
                hasNotice = true;
                notice = CompanionReportPayloadSave.From(actualNotice);
            }
        }

        internal AgentReport Read()
        {
            if ((hasEvidence && evidence == null) || (hasEncounter && encounter == null) || (hasNotice && notice == null))
                throw new ArgumentException("Missing companion report payload.");
            var author = new AgentId(observer);
            return new AgentReport(id, author, hasEvidence ? evidence.Evidence(author) : null,
                hasEncounter ? encounter.Encounter(author) : null, checkIn, created, expires,
                hasNotice ? notice.Notice(author) : null);
        }
    }
}
