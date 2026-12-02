using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public interface IEncounterMemory
    {
        bool RecordFirsthand(in AgentEncounter encounter);
        bool AcceptReport(in ReportReceipt receipt);
        void Collect(AgentId observer, long tick, List<AgentEncounter> destination);
    }
}
