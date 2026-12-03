using System;

namespace MochiGrove.Animation.Runtime.Timeline
{
    public readonly struct ClipSlice
    {
        public string ClipId { get; }
        public double InSeconds { get; }
        public double OutSeconds { get; }
        public int LoopTicks { get; }

        public ClipSlice(string clipId, double inSeconds, double outSeconds, int loopTicks = 0)
        {
            if (string.IsNullOrWhiteSpace(clipId) || !double.IsFinite(inSeconds) || !double.IsFinite(outSeconds) ||
                inSeconds < 0 || outSeconds < inSeconds || loopTicks < 0)
                throw new ArgumentException("Invalid animation clip slice.");
            (ClipId, InSeconds, OutSeconds, LoopTicks) = (clipId, inSeconds, outSeconds, loopTicks);
        }

        internal double Sample(double elapsed, long? duration)
        {
            double fraction = duration.HasValue ? (duration.Value == 0 ? 1 : Math.Clamp(elapsed / duration.Value, 0, 1)) :
                LoopTicks > 0 ? Math.Max(0, elapsed) % LoopTicks / LoopTicks : 0;
            return InSeconds + (OutSeconds - InSeconds) * fraction;
        }
    }
}
