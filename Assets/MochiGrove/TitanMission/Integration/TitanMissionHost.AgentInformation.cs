using System;
using MochiGrove.Agents.Runtime;
using MochiGrove.TitanMission.Runtime;
using Unity.Profiling;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost
    {
        [SerializeField] private SearchPolicy searchPolicy;
        [SerializeField] private ReportChannel reportHandoff;
        private SandboxInformation information;
        internal SandboxInformation AgentInformation => information;
        internal static readonly ProfilerMarker AgentStepMarker = new("MochiGrove.TitanMission.Agents.Step");

        private SandboxInformation PrepareAgentInformation(MissionSession candidate,
            AgentMissionCheckpoint checkpoint, EncounterMemory memory)
        {
            if (!searchPolicy && !reportHandoff && !candidate.Tuning.flow) return null;
            if (!searchPolicy || !reportHandoff) throw new InvalidOperationException("Assign both the search policy and handoff channel.");
            var saved = checkpoint?.information?.inTransit;
            if (saved != null && Array.Exists(saved, row => !field.Contains(row.position)))
                throw new System.IO.InvalidDataException("A saved report courier is outside the field.");
            return new SandboxInformation(candidate, witnesses, searchPolicy, reportHandoff, memory, checkpoint);
        }

        private void BindAgentInformation()
        {
            if (information == null) return;
            information.RestoreCourierPositions(agentCheckpoint?.information);
            information.Listen();
            foreach (var witness in witnesses) witness.BindInformation(information);
        }

        private void StepAgents(float dt)
        {
            using var agentSample = AgentStepMarker.Auto();
            StepPhysicalActions();
            StepExpedition(dt);
            var titanDestination = StepTitanScent();
            titan.Step(Session, actor.transform.position, dt, field, titanDestination, titanFreshScent.HasValue, sandbox.Wind);
            information?.ScanDeaths();
            StepScavengerBirds();
            MarkRoutineTime();
            information?.DeliverReports();
            foreach (var witness in witnesses) witness.Step(Session);
            missionPerception.Advance(AgentTick);
            foreach (var witness in witnesses) ScanWitnessWorld(witness);
            missionPerception.PublishObservations();
            information?.Step();
            StepAgentAppraisal();
            StepAgentTrade();
            StepDialogue();
        }
    }
}
