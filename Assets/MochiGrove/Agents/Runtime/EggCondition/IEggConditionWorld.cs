using System;

namespace MochiGrove.Agents.Runtime.EggCondition
{
    public interface IEggConditionWorld
    {
        // The sample covers every step from firstTick through sampledThrough, at the committed holder.
        bool TrySample(Guid egg, long firstTick, long throughTick, out long sampledThrough, out double celsius);

        // Atomically tombstone the exact ledger entry without publishing side effects. The condition owner publishes Lost.
        bool TryTombstone(in EggLost loss);
    }
}
