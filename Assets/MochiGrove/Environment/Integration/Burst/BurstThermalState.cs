using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration.Burst
{
    public readonly struct BurstThermalState
    {
        public const int CurrentVersion = 1;
        public readonly int Version;
        public readonly SourceIdentity Identity;
        public readonly string RegionId;
        public readonly Vector3 Origin;
        public readonly ThermalSourceSnapshot Profile;
        public readonly long StartTick, AppliedUntilTick, EndTick, Command;

        public BurstThermalState(SourceIdentity identity, string regionId, Vector3 origin, in ThermalSourceSnapshot profile,
            long startTick, long appliedUntilTick, long endTick, long command, int version = CurrentVersion) =>
            (Version, Identity, RegionId, Origin, Profile, StartTick, AppliedUntilTick, EndTick, Command) =
            (version, identity, regionId, origin, profile, startTick, appliedUntilTick, endTick, command);
    }
}
