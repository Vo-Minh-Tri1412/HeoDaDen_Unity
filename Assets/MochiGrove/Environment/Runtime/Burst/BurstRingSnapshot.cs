using System;
using System.Collections.Generic;

namespace MochiGrove.Environment.Runtime.Burst
{
    public readonly struct BurstRingSnapshot
    {
        public const int CurrentVersion = 1;
        public readonly int Version;
        public readonly long Revision;
        public readonly IReadOnlyList<BurstRingRecord> Records;

        public BurstRingSnapshot(long revision, BurstRingRecord[] records, int version = CurrentVersion) =>
            (Version, Revision, Records) = (version, revision, Array.AsReadOnly((BurstRingRecord[])records.Clone()));
    }
}
