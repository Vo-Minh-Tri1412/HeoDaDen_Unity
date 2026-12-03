using System;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal struct AgentEncounterMemorySave
    {
        public AgentEncounterSave firsthand;
        public AgentReceiptSave receipt;
        public bool heardReport;

        internal AgentEncounterMemorySave(EncounterMemoryRecord value)
        {
            heardReport = value.Receipt.HasValue;
            firsthand = heardReport ? null : new AgentEncounterSave(value.Encounter);
            receipt = heardReport ? new AgentReceiptSave(value.Receipt.Value) : default;
        }

        internal bool Restore(EncounterMemory memory, long tick) => heardReport
            ? receipt.received <= tick && memory.AcceptReport(receipt.ToReceipt())
            : firsthand != null && firsthand.observedTick <= tick && memory.RecordFirsthand(firsthand.ToEncounter());
    }
}
