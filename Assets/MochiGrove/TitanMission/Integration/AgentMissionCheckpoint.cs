using System;
using System.IO;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class AgentMissionCheckpoint
    {
        public AgentEncounterSave[] encounters;
        public AgentTradeSave[] trades;
        public AgentBodySave[] bodies;
        public PhysicalActionsSnapshot physicalActions;
        public AgentPhysicalState[] physicalActors;
        public long physicalExecution, heldPhysicalExecution;
        public bool sneaking;
        public AgentRecord[] wildlife;
        public AgentRoutineSave routines;
        public long routineDay;
        public float routineHour;

        internal static AgentMissionCheckpoint Read(string json, long tick)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var state = JsonUtility.FromJson<AgentMissionCheckpoint>(json);
                if (state?.encounters == null || state.trades == null || state.routineDay < 0 ||
                    !float.IsFinite(state.routineHour) || state.routineHour < 0 || state.routineHour >= 24)
                    throw new InvalidDataException("Invalid agent checkpoint.");
                var memory = new EncounterMemory();
                foreach (var record in state.encounters)
                    if (record == null || record.observedTick > tick || !memory.RecordFirsthand(record.ToEncounter()))
                        throw new InvalidDataException("Invalid or duplicate saved encounter.");
                foreach (var record in state.trades)
                    if (record?.encounter == null || record.tick < 0 || record.tick > tick ||
                        !record.ToReceipt().VendorEncounter.Observer.IsValid)
                        throw new InvalidDataException("Invalid saved trade.");
                if (state.bodies != null)
                {
                    foreach (var body in state.bodies)
                        if (body == null || body.deathTick > tick) throw new InvalidDataException("Invalid saved body.");
                    BodyEvidenceStore.Restore(new BodyEvidenceSnapshot
                    {
                        Bodies = Array.ConvertAll(state.bodies, body => body.ToRecord())
                    });
                }
                return state;
            }
            catch (Exception problem) when (problem is ArgumentException or FormatException)
            {
                throw new InvalidDataException("Invalid agent checkpoint.", problem);
            }
        }
    }
}
