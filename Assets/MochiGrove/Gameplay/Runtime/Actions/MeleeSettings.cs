using System;

namespace MochiGrove.Gameplay.Runtime.Actions
{
    public readonly struct MeleeSettings
    {
        public int ActiveStartTick { get; }
        public int ActiveEndTick { get; }
        public int MotionTicks { get; }
        public int ExitBlendTicks { get; }
        public int TotalTicks => MotionTicks + ExitBlendTicks;
        public float Damage { get; }
        public float Reach { get; }
        public float Radius { get; }

        public MeleeSettings(int activeStart, int activeEnd, int motion, int exitBlend, float damage, float reach, float radius)
        {
            if (activeStart < 0 || activeEnd <= activeStart || motion < activeEnd || exitBlend < 1 ||
                !float.IsFinite(damage) || damage < 0 || !float.IsFinite(reach) || reach <= 0 ||
                !float.IsFinite(radius) || radius <= 0)
                throw new ArgumentException("Invalid melee timing or hit volume.");
            ActiveStartTick = activeStart; ActiveEndTick = activeEnd;
            MotionTicks = motion; ExitBlendTicks = exitBlend;
            Damage = damage; Reach = reach; Radius = radius;
        }
    }
}
