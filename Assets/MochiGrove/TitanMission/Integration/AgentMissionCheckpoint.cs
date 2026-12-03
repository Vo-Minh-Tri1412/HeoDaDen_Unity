using System;
using System.IO;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Melee;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class AgentMissionCheckpoint
    {
        internal const int CurrentVersion = 1;
        public int version;
        public string attemptId;
        public AgentEncounterSave[] encounters;
        public AgentEncounterMemorySave[] memory;
        public AgentInformationSave information;
        public AgentTradeSave[] trades;
        public AgentBodySave[] bodies;
        public PhysicalActionsSnapshot physicalActions;
        public MeleeSaveSection melee;
        public long sessionExecution, cloakUntil;
        public SandboxFlareSave[] flares;
        public bool hasBurstWater;
        public float riverWater, bankWater;
        public SandboxTabbySave tabby;
        public SandboxKnowledgeSave[] knowledge;
        public SandboxDialogueSave[] dialogue;
        public SandboxEggSave egg;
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
                if (state != null && state.version > CurrentVersion)
                    throw new NotSupportedException("Unsupported agent checkpoint version: " + state.version);
                if (state == null || state.version < 0 || state.trades == null || state.routineDay < 0 ||
                    !float.IsFinite(state.routineHour) || state.routineHour < 0 || state.routineHour >= 24)
                    throw new InvalidDataException("Invalid agent checkpoint.");
                state.RestoreMemory(new EncounterMemory(), tick);
                if (state.version != 0 && state.information is { commandVersion: not 0 })
                    state.information?.ValidateClock(tick);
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
            catch (Exception problem) when (problem is ArgumentException or FormatException or NullReferenceException)
            {
                throw new InvalidDataException("Invalid agent checkpoint.", problem);
            }
        }

        internal void RestoreMemory(EncounterMemory target, long tick)
        {
            if (version == 0)
            {
                if (encounters == null) throw new InvalidDataException("Missing legacy encounter history.");
                foreach (var record in encounters)
                    if (record == null || record.observedTick > tick || !target.RecordFirsthand(record.ToEncounter()))
                        throw new InvalidDataException("Invalid or duplicate saved encounter.");
                return;
            }
            if (memory == null) throw new InvalidDataException("Missing encounter history.");
            foreach (var record in memory)
                if (!record.Restore(target, tick))
                    throw new InvalidDataException("Invalid or duplicate saved encounter.");
        }
    }
}
