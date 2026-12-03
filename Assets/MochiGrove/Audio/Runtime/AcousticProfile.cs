using System;

namespace MochiGrove.Audio.Runtime
{
    /// <summary>Authored output shared by pulse and loop rules. A single legacy cue can serve as a stack.</summary>
    public sealed class AcousticProfile
    {
        public string Id { get; }
        public string TraceKindId { get; }
        public string CueStackId { get; }
        public float RangeMeters { get; }
        public long LifetimeTicks { get; }
        public long RefreshTicks { get; }
        public bool Sustained => RefreshTicks > 0;
        public bool Background { get; }
        public float BaseIntensity { get; }
        public float ReferenceMagnitude { get; }
        public AcousticCurve MagnitudeGain { get; }

        public AcousticProfile(string id, string traceKindId, string cueStackId, float rangeMeters, long lifetimeTicks,
            float baseIntensity, float referenceMagnitude, AcousticCurve magnitudeGain, long refreshTicks = 0,
            bool background = false)
        {
            if (!AcousticValue.Id(id) || !AcousticValue.Id(traceKindId) || !AcousticValue.Id(cueStackId) ||
                !AcousticValue.NonNegative(rangeMeters) || rangeMeters == 0 || lifetimeTicks <= 0 ||
                refreshTicks < 0 || refreshTicks > (lifetimeTicks - 1) / 2 ||
                !AcousticValue.InRange(baseIntensity, 1) || !AcousticValue.NonNegative(referenceMagnitude) ||
                referenceMagnitude == 0 || magnitudeGain == null || magnitudeGain.MaxGain > 1 ||
                (background && refreshTicks == 0))
                throw new ArgumentException("Invalid acoustic profile.");

            (Id, TraceKindId, CueStackId, RangeMeters, LifetimeTicks, BaseIntensity, ReferenceMagnitude,
                MagnitudeGain, RefreshTicks, Background) = (id, traceKindId, cueStackId, rangeMeters, lifetimeTicks,
                baseIntensity, referenceMagnitude, magnitudeGain, refreshTicks, background);
        }

        public float SourceIntensity(float magnitude) =>
            BaseIntensity * MagnitudeGain.Sample((double)magnitude / ReferenceMagnitude);
    }
}
