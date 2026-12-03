using System;
using System.Collections.Generic;

namespace MochiGrove.PlayerFoundation.Runtime.Burst
{
    public readonly struct BurstCastingSnapshot
    {
        public const int CurrentVersion = 1;
        public readonly int Version;
        public readonly long HighestSequence, RecoverySequence;
        public readonly IReadOnlyList<BurstCastRecord> Committed;

        public BurstCastingSnapshot(long highestSequence, long recoverySequence, BurstCastRecord[] committed,
            int version = CurrentVersion) =>
            (Version, HighestSequence, RecoverySequence, Committed) =
            (version, highestSequence, recoverySequence, Array.AsReadOnly((BurstCastRecord[])committed.Clone()));
    }
}
