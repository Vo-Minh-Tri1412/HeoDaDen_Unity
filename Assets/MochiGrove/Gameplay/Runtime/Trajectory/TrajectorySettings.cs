using System;

namespace MochiGrove.Gameplay.Runtime.Trajectory
{
    public readonly struct TrajectorySettings
    {
        public float Range { get; }
        public float MaximumLength { get; }
        public float Spacing { get; }
        public float MinimumRadius { get; }
        public int MaximumRawPoints { get; }
        public int MaximumWorldPoints { get; }
        public float StrokeSpacing { get; }
        public float MinimumStroke { get; }
        public float Margin { get; }

        public TrajectorySettings(float range, float length, float spacing, float radius, int rawCount,
            int worldCount, float strokeSpacingPixels, float minimumStrokePixels, float marginPixels)
        {
            if (!Positive(range) || !Positive(length) || !Positive(spacing) || !Positive(radius) ||
                rawCount < 2 || rawCount > 256 || worldCount < 2 || worldCount > 256 ||
                !Positive(strokeSpacingPixels) || !Positive(minimumStrokePixels) ||
                !float.IsFinite(marginPixels) || marginPixels < 0 || marginPixels >= 540)
                throw new ArgumentException("Invalid trajectory geometry or stroke limits.");
            Range = range; MaximumLength = length; Spacing = spacing; MinimumRadius = radius;
            MaximumRawPoints = rawCount; MaximumWorldPoints = worldCount;
            StrokeSpacing = strokeSpacingPixels / 1080f; MinimumStroke = minimumStrokePixels / 1080f;
            Margin = marginPixels / 1080f;
        }

        private static bool Positive(float value) => float.IsFinite(value) && value > 0;
    }
}
