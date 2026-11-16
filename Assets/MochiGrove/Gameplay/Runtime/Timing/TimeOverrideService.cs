using System;
using System.Collections.Generic;

namespace MochiGrove.Gameplay.Runtime.Timing
{
    // Host-owned boundary around Unity's global time. Executions own only their individual leases.
    public sealed class TimeOverrideService : IDisposable
    {
        private readonly ITimeBackend backend;
        private readonly float originalScale;
        private readonly float originalFixedStep;
        private readonly List<TimeOverrideLease> leases = new List<TimeOverrideLease>();
        private bool disposed;
        public int ActiveLeaseCount => leases.Count;
        public float EffectiveScale => backend.Scale;

        public TimeOverrideService(ITimeBackend time)
        {
            backend = time ?? throw new ArgumentNullException(nameof(time));
            originalScale = time.Scale; originalFixedStep = time.FixedStep;
            if (!float.IsFinite(originalScale) || originalScale < 0 ||
                !float.IsFinite(originalFixedStep) || originalFixedStep <= 0)
                throw new ArgumentException("Invalid original global time values.");
        }

        public TimeOverrideLease Acquire(float factor)
        {
            if (disposed) throw new ObjectDisposedException(nameof(TimeOverrideService));
            if (!float.IsFinite(factor) || factor < 0 || factor > 1)
                throw new ArgumentOutOfRangeException(nameof(factor));
            if (factor > 0 && (originalFixedStep * factor <= 0 || (originalScale > 0 && originalScale * factor <= 0)))
                throw new ArgumentOutOfRangeException(nameof(factor), "Time factor underflows the engine clock.");
            var lease = new TimeOverrideLease(this, factor);
            leases.Add(lease);
            Apply();
            return lease;
        }

        internal void Release(TimeOverrideLease lease)
        {
            if (!disposed && leases.Remove(lease)) Apply();
        }

        private void Apply()
        {
            float factor = 1;
            foreach (var lease in leases) factor = Math.Min(factor, lease.Factor);
            backend.Scale = originalScale * factor;
            backend.FixedStep = factor > 0 ? originalFixedStep * factor : originalFixedStep;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var lease in leases) lease.Invalidate();
            leases.Clear();
            backend.Scale = originalScale;
            backend.FixedStep = originalFixedStep;
        }
    }
}
