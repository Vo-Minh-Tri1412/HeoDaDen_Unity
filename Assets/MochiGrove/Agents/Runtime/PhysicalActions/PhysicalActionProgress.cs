using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public struct PhysicalActionProgress
    {
        public AgentId actor;
        public long execution;
        public int actorGeneration;
        public AgentId targetActor;
        public string bodyId;
        public int targetGeneration;
        public string verbId;
        public long startTick;
        public int nextStage;
        public long stageStartTick;
        public AgentActionPhase phase;
        public bool releaseCommitted;
        public PhysicalReleaseCause releaseCause;

        internal PhysicalActionProgress(in PhysicalActionRequest request)
        {
            actor = request.Actor;
            execution = request.Execution;
            actorGeneration = request.ExecutionId.Driver.Generation;
            targetActor = request.Target.Actor;
            bodyId = request.Target.BodyId;
            targetGeneration = request.Target.Subject.Generation;
            verbId = request.VerbId;
            startTick = request.StartTick;
            nextStage = 0;
            stageStartTick = request.StartTick;
            phase = AgentActionPhase.Execute;
            releaseCommitted = false;
            releaseCause = PhysicalReleaseCause.None;
        }

        internal ActionExecutionId ExecutionId =>
            new(new SubjectRef(SubjectKind.Agent, actor.Value, actorGeneration), execution);

        internal PhysicalActionRequest Request =>
            new(ExecutionId, new PhysicalActionTarget(string.IsNullOrEmpty(bodyId)
                ? new SubjectRef(SubjectKind.Agent, targetActor.Value, targetGeneration)
                : new SubjectRef(SubjectKind.Body, bodyId, targetGeneration)), verbId, startTick);
    }
}
