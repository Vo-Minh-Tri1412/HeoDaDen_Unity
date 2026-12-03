using System;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal struct AgentReportSave
    {
        public string id, observer, checkIn;
        public AgentEvidenceSave evidence;
        public AgentEncounterSave encounter;
        public bool hasEvidence, hasEncounter;
        public long created, expires;

        internal AgentReportSave(AgentReport value)
        {
            id = value.ReportId;
            observer = value.OriginalObserver.Value;
            checkIn = value.CheckInId;
            hasEvidence = value.Evidence.HasValue;
            evidence = hasEvidence ? new AgentEvidenceSave(value.Evidence.Value) : default;
            hasEncounter = value.Encounter.HasValue;
            encounter = hasEncounter ? new AgentEncounterSave(value.Encounter.Value) : null;
            created = value.CreatedTick;
            expires = value.ExpiresTick;
        }

        internal AgentReport ToReport() => new(id, new AgentId(observer),
            hasEvidence ? evidence.ToEvidence() : null, hasEncounter ? encounter.ToEncounter() : null,
            string.IsNullOrEmpty(checkIn) ? null : checkIn, created, expires);
    }
}
