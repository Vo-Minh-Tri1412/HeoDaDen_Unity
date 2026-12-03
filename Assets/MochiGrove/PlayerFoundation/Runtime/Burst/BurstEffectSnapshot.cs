using System;
using System.Collections.Generic;

namespace MochiGrove.PlayerFoundation.Runtime.Burst
{
    public readonly struct BurstEffectSnapshot
    {
        public const int CurrentVersion = 1;
        public readonly int Version;
        public readonly IReadOnlyList<BurstCloakState> Cloaks;
        public readonly IReadOnlyList<BurstFlareState> Flares;

        public BurstEffectSnapshot(BurstCloakState[] cloaks, BurstFlareState[] flares, int version = CurrentVersion) =>
            (Version, Cloaks, Flares) = (version, Array.AsReadOnly((BurstCloakState[])cloaks.Clone()),
                Array.AsReadOnly((BurstFlareState[])flares.Clone()));
    }
}
