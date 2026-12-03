using System;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>EggCondition commits a durable loss for MissionFlow, Inventory, and checkpoint readers.</summary>
    public readonly struct EggLost
    {
        public readonly Guid Egg;
        public readonly EggLoss Cause;
        public readonly long Tick, Revision;
        public EggLost(Guid egg, EggLoss cause, long tick, long revision) =>
            (Egg, Cause, Tick, Revision) = (egg, cause, tick, revision);
    }
}
