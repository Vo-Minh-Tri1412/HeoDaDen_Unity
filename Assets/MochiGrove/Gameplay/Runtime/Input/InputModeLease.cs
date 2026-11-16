using System;

namespace MochiGrove.Gameplay.Runtime.Input
{
    public sealed class InputModeLease : IDisposable
    {
        private InputModeRouter owner;
        internal InputMode Mode { get; }
        internal InputModeLease(InputModeRouter source, InputMode mode) { owner = source; Mode = mode; }
        internal void Invalidate() { owner = null; }
        public void Dispose() { var previous = owner; owner = null; previous?.Release(this); }
    }
}
