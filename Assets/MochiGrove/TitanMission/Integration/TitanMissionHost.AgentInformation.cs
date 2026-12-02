using System;
using MochiGrove.Agents.Runtime;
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

        private void BindAgentInformation()
        {
            if (!searchPolicy && !reportHandoff) return;
            if (!searchPolicy || !reportHandoff) throw new InvalidOperationException("Assign both the search policy and handoff channel.");
            information = new SandboxInformation(Session, witnesses, searchPolicy, reportHandoff, encounterMemory, agentCheckpoint?.bodies);
            foreach (var witness in witnesses) witness.BindInformation(information);
        }

        private void StepAgents(float dt)
        {
            using var agentSample = AgentStepMarker.Auto();
            StepPhysicalActions();
            StepExpedition(dt);
            titan.Step(Session, actor.transform.position, dt, field);
            information?.ScanDeaths();
            StepScavengerBirds();
            MarkRoutineTime();
            information?.DeliverReports();
            foreach (var witness in witnesses)
            {
                var heard = witness.Step(Session, titanTarget);
                if (heard != null) Say(heard);
            }
            information?.Step();
            StepAgentAppraisal();
            StepAgentTrade();
        }
    }
}
