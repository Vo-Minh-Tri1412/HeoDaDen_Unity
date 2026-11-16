using System;

namespace MochiGrove.Gameplay.Runtime.Timing
{
    public sealed class SimulationClock
    {
        // Fixed gameplay contract for this slice; presentation never advances this clock.
        public const int TicksPerSecond = 60;
        public const double StepSeconds = 1.0 / TicksPerSecond;
        private double pending;
        public long Tick { get; private set; }
        public double Seconds => Tick * StepSeconds;

        public void Accumulate(double scaledSeconds)
        {
            if (double.IsNaN(scaledSeconds) || double.IsInfinity(scaledSeconds) || scaledSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(scaledSeconds));
            pending += scaledSeconds;
        }

        public bool TryStep()
        {
            if (pending + 1e-10 < StepSeconds) return false;
            pending -= StepSeconds;
            ++Tick;
            return true;
        }

        public void Reset() { pending = 0; Tick = 0; }
    }
}
