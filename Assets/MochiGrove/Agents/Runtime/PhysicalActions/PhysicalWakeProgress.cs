using System;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public struct PhysicalWakeProgress
    {
        public AgentId target;
        public AgentId actor;
        public long execution;
        public int sourceStage;
        public long wakeTick;
    }
}
