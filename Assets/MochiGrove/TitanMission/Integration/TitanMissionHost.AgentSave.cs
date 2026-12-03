using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Trade;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Inventory;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost
    {
        private AgentMissionCheckpoint agentCheckpoint;

        internal void CollectAgentEncounters(AgentId observer, List<AgentEncounter> destination) =>
            encounterMemory.Collect(observer, AgentTick, destination);

        private void PrepareAgentCheckpoint(MissionSession candidate, InventoryLedger ledger, bool selectCandidate)
        {
            long tick = (long)Math.Round(candidate.Data.clock * SimulationClock.TicksPerSecond);
            var checkpoint = AgentMissionCheckpoint.Read(candidate.Data.agentData, tick);
            try
            {
                var memory = new EncounterMemory();
                checkpoint?.RestoreMemory(memory, tick);
                var attention = PrepareAgentAppraisal(memory, out var source);
                var reports = PrepareAgentInformation(candidate, checkpoint, memory);
                ValidatePhysicalCustody(candidate, checkpoint, ledger, reports);
                var preparedRoutines = PrepareAgentRoutines(checkpoint, tick);
                var preparedPhysical = PreparePhysicalActions(candidate, checkpoint, attention, reports, tick);
                ValidateWildlifeCheckpoint(candidate, checkpoint);
                if (checkpoint?.trades.Length > 0)
                {
                    if (!vendorProfile || attention == null || preparedRoutines == null ||
                        Array.Exists(checkpoint.trades, trade => trade.vendor != vendorWitnessId || trade.customer != PlayerAgentId.Value))
                        throw new InvalidDataException("The checkpoint requires a different vendor binding.");
                    _ = new VendorTrade(ledger, preparedRoutines, attention, memory, this,
                        Array.ConvertAll(checkpoint.trades, value => value.ToReceipt()));
                }
                if (!selectCandidate) return;
                agentCheckpoint = checkpoint;
                encounterMemory = memory;
                signals = source;
                appraisal = attention;
                information = reports;
                routines = preparedRoutines;
                physical = preparedPhysical;
                routineDay = checkpoint?.routineDay ?? 0;
                lastRoutineHour = checkpoint?.routineHour ?? 0;
            }
            catch (Exception problem) when (checkpoint != null && (problem is ArgumentException or FormatException))
            {
                throw new InvalidDataException("Saved agent state is incompatible with sandbox definitions.", problem);
            }
        }

        private VendorTradeReceipt[] RestoreTrades() => agentCheckpoint == null
            ? Array.Empty<VendorTradeReceipt>()
            : Array.ConvertAll(agentCheckpoint.trades, record => record.ToReceipt());

        private void CaptureAgentCheckpoint()
        {
            if (encounterMemory == null) return;
            TransferCarriedDeath();
            information?.ScanDeaths();
            var recorded = new List<EncounterMemoryRecord>();
            encounterMemory.CollectRecords(recorded);
            Session.Data.agentData = JsonUtility.ToJson(new AgentMissionCheckpoint
            {
                version = AgentMissionCheckpoint.CurrentVersion,
                memory = recorded.Select(record => new AgentEncounterMemorySave(record)).ToArray(),
                information = information?.Capture(),
                trades = Array.ConvertAll(trade?.CaptureCompletedTrades() ?? Array.Empty<VendorTradeReceipt>(),
                    receipt => new AgentTradeSave(receipt)),
                bodies = information == null ? Array.Empty<AgentBodySave>() :
                    Array.ConvertAll(information.Bodies.CaptureSnapshot().Bodies, pair => new AgentBodySave(pair.Death, pair.Body)),
                physicalActions = physical?.CaptureSnapshot(),
                physicalActors = physical == null ? null :
                    Array.ConvertAll(witnesses, witness => witness.Physical.Capture(witness.transform)),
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
