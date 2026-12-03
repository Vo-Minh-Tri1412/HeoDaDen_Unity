using System;
using System.Collections.Generic;
using System.IO;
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

        private AgentRoutine PrepareAgentRoutines(AgentMissionCheckpoint checkpoint, long tick)
        {
            if (!patrolRoutine || !civilianRoutine || !vendorRoutine)
            {
                if (checkpoint?.routines?.progress?.Length > 0)
                    throw new InvalidDataException("The saved routines require missing sandbox definitions.");
                return null;
            }
            var service = new AgentRoutine(this);
            foreach (var route in tuning.witnesses)
            {
                var definition = route.routine;
                if (!definition)
                    definition = route.id == vendorWitnessId ? vendorRoutine : route.Military ? patrolRoutine : civilianRoutine;
                Dictionary<string, RoutineCheckInAssignment> assignments = null;
                if (route.Military)
                {
                    assignments = new Dictionary<string, RoutineCheckInAssignment>(StringComparer.Ordinal);
                    foreach (var block in definition.Blocks)
                        if (!string.IsNullOrEmpty(block.CheckInNodeId))
                            assignments.Add(block.Id, new RoutineCheckInAssignment(SandboxInformation.Unit,
                                SandboxInformation.CommandSite, SandboxInformation.Commander, AgentPoint(route.post)));
                }
                if (!service.TryBind(new AgentId(route.id), definition, out string error, assignments))
                    throw new InvalidOperationException($"{route.id}: {error}");
            }
            var saved = checkpoint?.routines;
            if (saved != null && (saved.progress == null || saved.checkIns == null ||
                Array.Exists(saved.progress, value => value == null || value.lastTick > tick) ||
                Array.Exists(saved.checkIns, value => value == null || value.missed > tick || value.received > tick) ||
                saved.learned != null && Array.Exists(saved.learned, row => row == null || row.tick > tick) ||
                !service.TryRestore(saved.ToSnapshot())))
                throw new InvalidDataException("The saved routines do not match the sandbox route or clock.");
            return service;
        }

        private void BindAgentRoutines()
        {
            if (routines == null) return;
            foreach (var witness in witnesses) witness.BindRoutine(StepWitnessRoutine);
            if (information == null) return;
            routines.CheckInOpened += QueueRoutineCheckIn;
            routines.CheckInMissed += MissRoutineCheckIn;
            information.CheckInReceived += ReceiveRoutineCheckIn;
            if (agentCheckpoint?.routines != null && agentCheckpoint.version == 0)
                foreach (var saved in routines.CaptureSnapshot().CheckIns)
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
