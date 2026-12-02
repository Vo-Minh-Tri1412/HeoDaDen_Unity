using System;

namespace MochiGrove.Agents.Runtime
{
    [Flags]
    public enum AgentUpdate
    {
        None = 0,
        Scan = 1,
        Evaluate = 2
    }
}
