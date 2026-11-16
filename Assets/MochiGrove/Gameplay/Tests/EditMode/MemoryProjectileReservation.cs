using System;
using MochiGrove.Gameplay.Runtime.Abilities;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class MemoryProjectileReservation : IProjectileReservation
    {
        public bool Activated { get; private set; }
        public bool Released { get; private set; }
        public Action OnActivate { get; set; }
        public bool Activate() { if (Released) return false; Activated = true; OnActivate?.Invoke(); return true; }
        public void Dispose() { if (!Activated) Released = true; }
    }
}
