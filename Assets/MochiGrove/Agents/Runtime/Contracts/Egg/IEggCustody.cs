using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>The Inventory custody adapter owns egg placement and revision for EggCondition, Agent decisions, and MissionFlow.</summary>
    public interface IEggCustody
    {
        bool TryLocate(Guid egg, out string containerId, out AgentWorldPoint location, out long revision);
        bool TryMove(in ActionEffectKey moveKey, long tick, Guid egg, long expectedRevision,
            EggMove move, string targetContainerId, in AgentWorldPoint target, out long committedRevision);
    }
}
