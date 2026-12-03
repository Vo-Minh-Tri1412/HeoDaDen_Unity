using System;

namespace MochiGrove.Agents.Runtime.Claims
{
    [Flags]
    public enum TrustBehaviour
    {
        None = 0,
        Verify = 1,
        StayClose = 2,
        FewerFarTasks = 4
    }
}
