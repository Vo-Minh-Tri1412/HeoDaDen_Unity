using System;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public sealed class PhysicalActionsSnapshot
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public long tick;
        public PhysicalActionProgress[] executions;
        public PhysicalWakeProgress[] wakes;
    }
}
