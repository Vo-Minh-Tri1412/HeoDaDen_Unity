using System;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public struct AgentScheduleProfile
    {
        public AgentCadence near, far, unloaded;

        internal bool IsValid => near.IsValid && far.IsValid && unloaded.IsValid;

        public static AgentScheduleProfile Default => new()
        {
            near = new AgentCadence(12, 18),
            far = new AgentCadence(48, 60),
            unloaded = new AgentCadence(0, 180)
        };

        public AgentCadence For(AgentDetail detail) => detail switch
        {
            AgentDetail.Near => near,
            AgentDetail.Far => far,
            AgentDetail.Unloaded => unloaded,
            _ => throw new ArgumentOutOfRangeException(nameof(detail))
        };
    }
}
