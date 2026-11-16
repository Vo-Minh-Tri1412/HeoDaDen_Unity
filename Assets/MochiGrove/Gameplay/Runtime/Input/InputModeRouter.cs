using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Input
{
    public sealed class InputModeRouter : IDisposable
    {
        private readonly ICursorBackend cursor;
        private readonly CursorLockMode originalLock;
        private readonly bool originalVisibility;
        private readonly List<InputModeLease> leases = new List<InputModeLease>();
        private bool discardDelta = true;
        private bool disposed;
        public InputMode Mode { get; private set; }
        public int ActiveLeaseCount => leases.Count;
        public event Action<InputMode> Changed;

        public InputModeRouter(ICursorBackend backend)
        {
            cursor = backend ?? throw new ArgumentNullException(nameof(backend));
            originalLock = cursor.Lock; originalVisibility = cursor.Visible;
            Apply();
        }

        public InputModeLease Acquire(InputMode mode)
        {
            if (disposed) throw new ObjectDisposedException(nameof(InputModeRouter));
            if (mode != InputMode.Drawing && mode != InputMode.UI) throw new ArgumentOutOfRangeException(nameof(mode));
            var lease = new InputModeLease(this, mode);
            leases.Add(lease); Apply();
            return lease;
        }

        internal void Release(InputModeLease lease)
        {
            if (!disposed && leases.Remove(lease)) Apply();
        }

        private void Apply()
        {
            InputMode next = InputMode.Camera;
            foreach (var lease in leases) if ((int)lease.Mode > (int)next) next = lease.Mode;
            cursor.Lock = next == InputMode.UI ? CursorLockMode.None : CursorLockMode.Locked;
            cursor.Visible = next == InputMode.UI;
            if (Mode == next) return;
            Mode = next; discardDelta = true;
            Changed?.Invoke(next);
        }

        public RoutedPointerDelta Route(Vector2 delta)
        {
            if (disposed) throw new ObjectDisposedException(nameof(InputModeRouter));
            if (discardDelta || Mode == InputMode.UI)
            { discardDelta = false; return new RoutedPointerDelta(Mode, Vector2.zero); }
            return new RoutedPointerDelta(Mode, delta);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var lease in leases) lease.Invalidate();
            leases.Clear();
            cursor.Lock = originalLock; cursor.Visible = originalVisibility;
        }
    }
}
