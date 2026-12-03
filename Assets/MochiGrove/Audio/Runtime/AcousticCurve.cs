using System;

namespace MochiGrove.Audio.Runtime
{
    /// <summary>Piecewise linear gain with nonnegative inputs and flat extrapolation.</summary>
    public sealed class AcousticCurve
    {
        private readonly (float Input, float Gain)[] points;
        public float GainAtZero => points[0].Gain;
        public float MaxGain { get; }

        public AcousticCurve(params (float Input, float Gain)[] points)
        {
            if (points == null || points.Length == 0 || points[0].Input != 0)
                throw new ArgumentException("An acoustic curve must start at input zero.", nameof(points));

            this.points = ((float Input, float Gain)[])points.Clone();
            for (int i = 0; i < points.Length; i++)
            {
                var point = points[i];
                if (!AcousticValue.NonNegative(point.Input) || !AcousticValue.NonNegative(point.Gain) ||
                    (i > 0 && point.Input <= points[i - 1].Input))
                    throw new ArgumentException("Invalid or unordered acoustic curve points.", nameof(points));
                MaxGain = Math.Max(MaxGain, point.Gain);
            }
        }

        public float Sample(double input)
        {
            for (int i = 1; i < points.Length; i++)
            {
                var left = points[i - 1];
                var right = points[i];
                if (input <= right.Input)
                    return (float)(left.Gain + ((double)right.Gain - left.Gain) *
                        Math.Max(0, input - left.Input) / (right.Input - left.Input));
            }
            return points[points.Length - 1].Gain;
        }
    }
}
