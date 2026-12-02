using System;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public struct PhysicalActionProgress
    {
        public AgentId actor;
        public long execution;
        public AgentId targetActor;
        public string bodyId;
        public string verbId;
        public long startTick;
        public int nextStage;
        public long stageStartTick;
        public AgentActionPhase phase;
        public bool releaseCommitted;

        internal PhysicalActionProgress(in PhysicalActionRequest request)
        {
            actor = request.Actor;
            execution = request.Execution;
            targetActor = request.Target.Actor;
            bodyId = request.Target.BodyId;
            verbId = request.VerbId;
            startTick = request.StartTick;
            nextStage = 0;
            stageStartTick = request.StartTick;
            phase = AgentActionPhase.Execute;
            releaseCommitted = false;
        }

        internal PhysicalActionRequest Request =>
            new(actor, execution, new PhysicalActionTarget(targetActor, bodyId), verbId, startTick);
    }
}
