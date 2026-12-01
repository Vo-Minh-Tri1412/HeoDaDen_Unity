using System;
using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Actions
{
    /// <summary>Tick boundaries. The active interval includes its start and excludes its end.</summary>
    public readonly struct ActionTiming
    {
        public int ActiveStart { get; }
        public int ActiveEnd { get; }
        public int MotionEnd { get; }
        public int ExitBlend { get; }
        public int Duration => MotionEnd + ExitBlend;
        public bool IsValid => Duration > 0;

        public ActionTiming(int activeStart, int activeEnd, int motionEnd, int exitBlend)
        {
            if (activeStart < 0 || activeEnd <= activeStart || motionEnd < activeEnd ||
                exitBlend < 0 || motionEnd > int.MaxValue - exitBlend)
                throw new ArgumentException("Invalid action timing.");
            ActiveStart = activeStart;
            ActiveEnd = activeEnd;
            MotionEnd = motionEnd;
            ExitBlend = exitBlend;
        }

        public static int ToTicks(float seconds)
        {
            if (!float.IsFinite(seconds) || seconds < 0 || seconds > 60)
                throw new ArgumentOutOfRangeException(nameof(seconds));
            return Mathf.RoundToInt(seconds * SimulationClock.TicksPerSecond);
        }
    }
}
