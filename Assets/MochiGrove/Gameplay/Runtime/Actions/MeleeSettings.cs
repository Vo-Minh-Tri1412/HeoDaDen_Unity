using System;

namespace MochiGrove.Gameplay.Runtime.Actions
{
    public readonly struct MeleeSettings
    {
        public ActionTiming Timing { get; }
        public int ActiveStartTick => Timing.ActiveStart;
        public int ActiveEndTick => Timing.ActiveEnd;
        public int MotionTicks => Timing.MotionEnd;
        public int ExitBlendTicks => Timing.ExitBlend;
        public int TotalTicks => Timing.Duration;
        public bool CanDodgeInRecovery { get; }
        public float Damage { get; }
        public float Reach { get; }
        public float Radius { get; }

        public MeleeSettings(int activeStart, int activeEnd, int motion, int exitBlend, float damage, float reach, float radius,
            bool canDodgeInRecovery = false)
        {
            if (exitBlend < 1 ||
                !float.IsFinite(damage) || damage < 0 || !float.IsFinite(reach) || reach <= 0 ||
                !float.IsFinite(radius) || radius <= 0)
                throw new ArgumentException("Invalid melee timing or hit volume.");
            Timing = new ActionTiming(activeStart, activeEnd, motion, exitBlend);
            CanDodgeInRecovery = canDodgeInRecovery;
            Damage = damage; Reach = reach; Radius = radius;
        }
    }
}
