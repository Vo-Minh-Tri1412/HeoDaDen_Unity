using System;

namespace MochiGrove.Audio.Runtime
{
    /// <summary>Deterministic variation and gain for a presenter using the existing cue table.</summary>
    public static class AcousticPresentation
    {
        public static int VariantIndex(uint sessionSeed, string traceId, int layer, int clipCount)
        {
            if (!AcousticValue.Id(traceId) || layer < 0 || clipCount <= 0) return -1;
            unchecked
            {
                uint hash = 2166136261u;
                hash = (hash ^ sessionSeed) * 16777619u;
                foreach (char character in traceId)
                    hash = (hash ^ character) * 16777619u;
                hash = (hash ^ (uint)layer) * 16777619u;
                return (int)(hash % (uint)clipCount);
            }
        }

        public static float Gain(float cueGain, float variantGain, float receivedStrength)
        {
            if (!AcousticValue.InRange(cueGain, 1) || !AcousticValue.NonNegative(variantGain) ||
                !AcousticValue.InRange(receivedStrength, 1))
                throw new ArgumentException("Invalid spatial playback gain.");
            return AcousticValue.Unit(cueGain * (double)variantGain * receivedStrength);
        }
    }
}
