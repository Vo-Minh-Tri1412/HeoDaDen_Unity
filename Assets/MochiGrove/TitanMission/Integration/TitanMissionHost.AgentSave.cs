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
        private string attemptId;

        internal void CollectAgentEncounters(AgentId observer, List<AgentEncounter> destination) =>
            encounterMemory.Collect(observer, AgentTick, destination);

        private void PrepareAgentCheckpoint(MissionSession candidate, InventoryLedger ledger, bool selectCandidate)
        {
            long tick = (long)Math.Round(candidate.Data.clock * SimulationClock.TicksPerSecond);
            var checkpoint = AgentMissionCheckpoint.Read(candidate.Data.agentData, tick);
            try
            {
                if (checkpoint != null)
                {
                    if (!string.IsNullOrEmpty(checkpoint.attemptId) && !Guid.TryParseExact(checkpoint.attemptId, "N", out _))
                        throw new InvalidDataException("Invalid sandbox attempt ID.");
                    bool lost = candidate.Data.sandbox.eggOwner == SandboxEggOwner.Lost;
                    var egg = checkpoint.egg;
                    if (lost != (egg != null && egg.loss != EggLoss.None) ||
                        egg != null && (egg.tick < 0 || egg.tick > tick ||
                            !Enum.IsDefined(typeof(EggLoss), egg.loss) ||
                            !(egg.freshness >= 0 && egg.freshness <= 1) || !(egg.integrity > 0 && egg.integrity <= 1) ||
                            (egg.loss == EggLoss.Spoiled) != (egg.freshness == 0)))
                        throw new InvalidDataException("Egg condition disagrees with the saved holder.");
                    if (checkpoint.sessionExecution < 0 || checkpoint.sessionExecution == long.MaxValue ||
                        checkpoint.cloakUntil < 0 || checkpoint.cloakUntil > tick + 15 * SimulationClock.TicksPerSecond ||
                        checkpoint.hasBurstWater && (!(checkpoint.riverWater >= 0 && checkpoint.riverWater <= 4) ||
                            !(checkpoint.bankWater >= 0 && checkpoint.bankWater <= 4)))
                        throw new InvalidDataException("Invalid sandbox action or Burst state.");
                    if (checkpoint.flares != null && Array.Exists(checkpoint.flares, flare =>
                        flare == null || string.IsNullOrWhiteSpace(flare.traceId) || string.IsNullOrWhiteSpace(flare.profile) ||
                        string.IsNullOrWhiteSpace(flare.element) || flare.execution <= 0 ||
                        flare.execution > checkpoint.sessionExecution || flare.launched < 0 || flare.launched > tick ||
                        flare.expires <= flare.launched || flare.expires - flare.launched > 20 * SimulationClock.TicksPerSecond ||
                        !float.IsFinite(flare.origin.x) || !float.IsFinite(flare.origin.y) || !float.IsFinite(flare.origin.z)))
                        throw new InvalidDataException("Invalid saved flare.");
                }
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
                string candidateAttempt = string.IsNullOrEmpty(checkpoint?.attemptId)
                    ? Guid.NewGuid().ToString("N") : checkpoint.attemptId;
                var preparedKnowledge = PrepareKnowledge(candidate, checkpoint, candidateAttempt, tick);
                var preparedDialogue = PrepareDialogue(checkpoint, candidateAttempt, tick, candidate.TraceField);
                if (!selectCandidate) return;
                agentCheckpoint = checkpoint;
                attemptId = candidateAttempt;
                knowledge = preparedKnowledge;
                dialogue = preparedDialogue;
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
                attemptId = attemptId,
                memory = recorded.Select(record => new AgentEncounterMemorySave(record)).ToArray(),
                information = information?.Capture(),
                trades = Array.ConvertAll(trade?.CaptureCompletedTrades() ?? Array.Empty<VendorTradeReceipt>(),
                    receipt => new AgentTradeSave(receipt)),
                bodies = information == null ? Array.Empty<AgentBodySave>() :
                    Array.ConvertAll(information.Bodies.CaptureSnapshot().Bodies, pair => new AgentBodySave(pair.Death, pair.Body)),
                physicalActions = physical?.CaptureSnapshot(),
                melee = CaptureSandboxMelee(),
                sessionExecution = sessionExecution,
                cloakUntil = CloakUntil(),
                flares = CaptureBurstFlares(),
                hasBurstWater = riverBurstWater || agentCheckpoint?.hasBurstWater == true,
                riverWater = riverBurstWater ? riverBurstWater.Amount : agentCheckpoint?.riverWater ?? 0,
                bankWater = bankBurstWater ? bankBurstWater.Amount : agentCheckpoint?.bankWater ?? 0,
                tabby = CaptureTabby(),
                knowledge = CaptureKnowledge(),
                dialogue = CaptureDialogue(),
                egg = CaptureEggCondition(),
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
