using System;

namespace MochiGrove.Gameplay.Runtime.Movement
{
    // Distance is measured by the motor. The phase uses contacts rather than rendered strides.
    public sealed class GaitClock
    {
        private readonly double entry;
        private bool tracking;
        public double Steps { get; private set; }

        public GaitClock(double entry = -.35)
        {
            if (!double.IsFinite(entry) || entry < -1 || entry > 0) throw new ArgumentOutOfRangeException(nameof(entry));
            this.entry = entry;
            Reset();
        }

        public void Advance(bool supported, double distanceInContacts, out long first, out long last)
        {
            first = 0;
            last = -1;
            if (!supported)
            {
                Reset();
                return;
            }
            if (!double.IsFinite(distanceInContacts) || distanceInContacts <= 0) return;
            if (!tracking)
            {
                tracking = true;
                Steps = entry;
            }
            first = (long)Math.Floor(Steps) + 1;
            Steps += distanceInContacts;
            last = (long)Math.Floor(Steps);
        }

        public void Reset()
        {
            tracking = false;
            Steps = entry;
        }
    }
}
