using System;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct SightBand
    {
        public float RangeMeters { get; }
        public float HorizontalDegrees { get; }
        public float VerticalDegrees { get; }
        public float Gain { get; }

        public SightBand(float rangeMeters, float horizontalDegrees, float verticalDegrees, float gain)
        {
            if (!float.IsFinite(rangeMeters) || rangeMeters < 0 ||
                !float.IsFinite(horizontalDegrees) || horizontalDegrees < 0 || horizontalDegrees > 360 ||
                !float.IsFinite(verticalDegrees) || verticalDegrees <= 0 || verticalDegrees > 180 ||
                rangeMeters > 0 && horizontalDegrees <= 0 || !AppraisalReadings.Is01(gain))
                throw new ArgumentOutOfRangeException(nameof(rangeMeters), "Invalid sight band.");
            (RangeMeters, HorizontalDegrees, VerticalDegrees, Gain) =
                (rangeMeters, horizontalDegrees, verticalDegrees, gain);
        }

        internal bool Contains(in SightPoint point) =>
            RangeMeters > 0 && point.RangeM >= 0 && point.RangeM <= RangeMeters &&
            Math.Abs(point.YawDeg) <= HorizontalDegrees * 0.5f &&
            Math.Abs(point.PitchDeg) <= VerticalDegrees * 0.5f;
    }
}
