using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Trade;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost
    {
        private AgentMissionCheckpoint agentCheckpoint;

        internal void CollectAgentEncounters(AgentId observer, List<AgentEncounter> destination) =>
            encounterMemory.Collect(observer, AgentTick, destination);

        private void RestoreAgentEncounters()
        {
            agentCheckpoint = AgentMissionCheckpoint.Read(Session.Data.agentData, AgentTick);
            if (agentCheckpoint == null) return;
            foreach (var entry in agentCheckpoint.encounters)
                encounterMemory.RecordFirsthand(entry.ToEncounter());
            routineDay = agentCheckpoint.routineDay;
            lastRoutineHour = agentCheckpoint.routineHour;
        }

        private VendorTradeReceipt[] RestoreTrades() => agentCheckpoint == null
            ? Array.Empty<VendorTradeReceipt>()
            : Array.ConvertAll(agentCheckpoint.trades, record => record.ToReceipt());

        private void CaptureAgentCheckpoint()
        {
            if (encounterMemory == null) return;
            var recorded = new List<EncounterMemoryRecord>();
            foreach (var observer in observerIds) encounterMemory.CollectRecords(observer, recorded);
            Session.Data.agentData = JsonUtility.ToJson(new AgentMissionCheckpoint
            {
                encounters = recorded.Where(record => !record.Receipt.HasValue)
                    .Select(record => new AgentEncounterSave(record.Encounter)).ToArray(),
                trades = Array.ConvertAll(trade?.CaptureCompletedTrades() ?? Array.Empty<VendorTradeReceipt>(),
                    receipt => new AgentTradeSave(receipt)),
                bodies = information == null ? Array.Empty<AgentBodySave>() :
                    Array.ConvertAll(information.Bodies.CaptureSnapshot().Bodies, pair => new AgentBodySave(pair.Death, pair.Body)),
                physicalActions = physical?.CaptureSnapshot(),
                physicalActors = physical == null ? null : Array.ConvertAll(witnesses, witness => witness.Physical),
                physicalExecution = physicalExecution,
                heldPhysicalExecution = heldPhysicalExecution,
                sneaking = sneaking,
                wildlife = wildlifeRecords.Values.OrderBy(record => record.Id.Value, StringComparer.Ordinal).ToArray(),
                routines = routines == null ? null : new AgentRoutineSave(routines.CaptureSnapshot()),
                routineDay = routineDay,
                routineHour = lastRoutineHour
            });
        }
    }
}
