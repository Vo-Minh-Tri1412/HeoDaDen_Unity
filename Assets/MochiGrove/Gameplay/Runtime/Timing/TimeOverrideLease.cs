using System;

namespace MochiGrove.Gameplay.Runtime.Timing
{
    public sealed class TimeOverrideLease : IDisposable
    {
        private TimeOverrideService owner;
        internal float Factor { get; }
        internal TimeOverrideLease(TimeOverrideService source, float factor) { owner = source; Factor = factor; }
        internal void Invalidate() { owner = null; }
        public void Dispose()
        {
            var previous = owner;
            owner = null;
            previous?.Release(this);
        }
    }
}
