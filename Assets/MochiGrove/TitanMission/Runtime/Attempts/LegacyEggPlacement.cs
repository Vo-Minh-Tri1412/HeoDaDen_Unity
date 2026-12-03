using System;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Runtime.Attempts
{
    public readonly struct LegacyEggPlacement
    {
        public readonly SandboxEggOwner Owner;
        public readonly Guid PhysicalId, EntryId;
        public readonly string ContainerId;
        public readonly AgentWorldPoint Position;
        public readonly double Celsius, Freshness, Integrity;

        public LegacyEggPlacement(SandboxEggOwner owner, Guid physicalId, Guid entryId, string containerId,
            AgentWorldPoint position, double celsius, double freshness, double integrity) =>
            (Owner, PhysicalId, EntryId, ContainerId, Position, Celsius, Freshness, Integrity) =
            (owner, physicalId, entryId, containerId, position, celsius, freshness, integrity);
    }
}
