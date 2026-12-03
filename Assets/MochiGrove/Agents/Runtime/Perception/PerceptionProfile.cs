using System;

namespace MochiGrove.Agents.Runtime
{
    public sealed class PerceptionProfile
    {
        public AgentSenses Senses { get; }
        public SightBand Primary { get; }
        public SightBand Peripheral { get; }
        public float RisePerSecond { get; }
        public float DecayPerSecond { get; }
        public float EnterAttention { get; }
        public float ExitAttention { get; }
        public float DetailThreshold { get; }
        public float RecognitionQuality { get; }
        public int MaxNearLeaseTicks { get; }
        public int ContinuityTicks { get; }
        public int EvidenceLifetimeTicks { get; }
        public float TraceSightThreshold { get; }
        public float HearingCellMinMeters { get; }
        public float HearingCellMaxMeters { get; }

        public PerceptionProfile(in AgentSenses senses, float primaryVerticalDegrees, in SightBand peripheral,
            float risePerSecond, float decayPerSecond, float enterAttention, float exitAttention,
            float detailThreshold, float recognitionQuality, int maxNearLeaseTicks, int continuityTicks,
            int evidenceLifetimeTicks, float traceSightThreshold, float hearingCellMinMeters, float hearingCellMaxMeters)
        {
            if (!senses.IsValid || !float.IsFinite(risePerSecond) || risePerSecond <= 0 ||
                !float.IsFinite(decayPerSecond) || decayPerSecond <= 0 ||
                !AppraisalReadings.Is01(exitAttention) || exitAttention >= enterAttention ||
                !AppraisalReadings.Is01(enterAttention) || enterAttention > detailThreshold ||
                !AppraisalReadings.Is01(detailThreshold) || !AppraisalReadings.Is01(recognitionQuality) ||
                maxNearLeaseTicks <= 0 || continuityTicks < 0 || evidenceLifetimeTicks <= 0 ||
                !AppraisalReadings.Is01(traceSightThreshold) || traceSightThreshold <= 0 ||
                !float.IsFinite(hearingCellMinMeters) || !float.IsFinite(hearingCellMaxMeters) ||
                hearingCellMinMeters <= 0 || hearingCellMaxMeters < hearingCellMinMeters)
                throw new ArgumentException("Invalid perception tuning.");
            Primary = new SightBand(senses.sightRange, senses.fieldOfView, primaryVerticalDegrees, 1);
            if (peripheral.RangeMeters > 0 && (peripheral.HorizontalDegrees < Primary.HorizontalDegrees ||
                peripheral.VerticalDegrees < Primary.VerticalDegrees))
                throw new ArgumentException("Primary angles must fit inside the peripheral band.", nameof(peripheral));
            Senses = senses;
            Peripheral = peripheral;
            RisePerSecond = risePerSecond;
            DecayPerSecond = decayPerSecond;
            EnterAttention = enterAttention;
            ExitAttention = exitAttention;
            DetailThreshold = detailThreshold;
            RecognitionQuality = recognitionQuality;
            MaxNearLeaseTicks = maxNearLeaseTicks;
            ContinuityTicks = continuityTicks;
            EvidenceLifetimeTicks = evidenceLifetimeTicks;
            TraceSightThreshold = traceSightThreshold;
            HearingCellMinMeters = hearingCellMinMeters;
            HearingCellMaxMeters = hearingCellMaxMeters;
        }
    }
}
