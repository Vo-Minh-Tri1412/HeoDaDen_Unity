using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost : IRoutineWorld
    {
        [SerializeField] private AgentRoutineDefinition patrolRoutine, civilianRoutine, vendorRoutine;
        private AgentRoutine routines;
        private float lastRoutineHour;
        private long routineDay;
        private MissionWitnessView routeActor;
        private bool routePresent;

        private void BindAgentRoutines()
        {
            if (!patrolRoutine || !civilianRoutine || !vendorRoutine) return;
            routines = new AgentRoutine(this);
            for (int i = 0; i < witnesses.Length; i++)
            {
                var witness = witnesses[i];
                var definition = witness.Identity == vendorWitnessId ? vendorRoutine :
                    witness.Route.Military ? patrolRoutine : civilianRoutine;
                Dictionary<string, RoutineCheckInAssignment> assignments = null;
                if (witness.Route.Military)
                {
                    assignments = new Dictionary<string, RoutineCheckInAssignment>(StringComparer.Ordinal);
                    foreach (var block in definition.Blocks)
                        if (!string.IsNullOrEmpty(block.CheckInNodeId))
                            assignments.Add(block.Id, new RoutineCheckInAssignment(SandboxInformation.Unit,
                                SandboxInformation.CommandSite, SandboxInformation.Commander, AgentPoint(witness.Route.post)));
                }
                if (!routines.TryBind(observerIds[i], definition, out string error, assignments))
                    throw new InvalidOperationException($"{witness.Identity}: {error}");
                witness.BindRoutine(StepWitnessRoutine);
            }
            var savedRoutines = agentCheckpoint?.routines?.ToSnapshot();
            if (savedRoutines != null && !routines.TryRestore(savedRoutines))
                throw new InvalidOperationException("The saved routines do not match the sandbox route.");
            if (information == null) return;
            routines.CheckInOpened += QueueRoutineCheckIn;
            routines.CheckInMissed += MissRoutineCheckIn;
            information.CheckInReceived += ReceiveRoutineCheckIn;
            if (savedRoutines != null)
                foreach (var saved in savedRoutines.CheckIns)
                    if (!saved.ReceivedTick.HasValue && saved.CheckIn.MissedTick < 0 && saved.CheckIn.DueTick >= AgentTick)
                        QueueRoutineCheckIn(saved.CheckIn);
        }

        private void UnbindAgentRoutines()
        {
            if (routines == null || information == null) return;
            routines.CheckInOpened -= QueueRoutineCheckIn;
            routines.CheckInMissed -= MissRoutineCheckIn;
            information.CheckInReceived -= ReceiveRoutineCheckIn;
        }

        private void MarkRoutineTime()
        {
            float hour = sandbox.WorldHour;
            if (hour < lastRoutineHour) routineDay++;
            lastRoutineHour = hour;
        }

        private bool StepWitnessRoutine(MissionWitnessView witness, bool interrupted)
        {
            const string reason = "interrupted";
            var id = new AgentId(witness.Identity);
            if (interrupted) routines.TryInterrupt(id, reason);
            else routines.TryResume(id, reason);
            routeActor = witness;
            routePresent = false;
            routines.Step(id, new RoutineTime(AgentTick, routineDay, lastRoutineHour));
            routeActor = null;
            return routePresent;
        }

        private void QueueRoutineCheckIn(RoutineCheckIn checkIn) => information.QueueCheckIn(checkIn);
        private void MissRoutineCheckIn(RoutineCheckIn checkIn) => information.RecordMissedCheckIn(checkIn);
        private void ReceiveRoutineCheckIn(ReportReceipt receipt) =>
            routines.AcknowledgeCheckIn(receipt.Delivery.Report.CheckInId, receipt);

        bool IRoutineWorld.TryResolveSite(string id, out AgentWorldPoint position)
        {
            position = AgentPoint(routeActor ? routeActor.Route.post : default);
            return routeActor && id == "current-mission-route";
        }

        RoutineTravelStatus IRoutineWorld.TravelTo(AgentId agent, AgentWorldPoint destination, long tick)
        {
            // The existing layout supplies the exact recurring route and its campaign time.
            routePresent = routeActor && routeActor.ProjectCampaignRoute(Session);
            return routePresent ? RoutineTravelStatus.Moving : RoutineTravelStatus.Unknown;
        }

        void IRoutineWorld.StopTravel(AgentId agent) { }
        void IRoutineWorld.Look(AgentId agent, Vector3 direction) { }
    }
}
