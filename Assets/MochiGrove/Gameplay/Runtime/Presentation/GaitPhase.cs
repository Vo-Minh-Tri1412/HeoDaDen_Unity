using System;

namespace MochiGrove.Gameplay.Runtime.Presentation
{
    internal struct GaitPhase
    {
        private const double StartBeforeLeft = -.35;
        private bool tracking;
        internal double Steps { get; private set; }

        internal bool Advance(bool groundedLocomotion, double distanceInSteps, out FootSide planted)
        {
            planted = default;
            if (!groundedLocomotion)
            {
                Reset();
                return false;
            }
            if (!tracking)
            {
                tracking = true;
                Steps = StartBeforeLeft;
            }
            double last = Math.Floor(Steps);
            Steps += distanceInSteps;
            double current = Math.Floor(Steps);
            if (current == last) return false;
            // After a hitch apply the most recent contact. Older poses were never presented.
            planted = current % 2 == 0 ? FootSide.Left : FootSide.Right;
            return true;
        }

        internal void Reset()
        {
            tracking = false;
            Steps = StartBeforeLeft;
        }
    }
}
