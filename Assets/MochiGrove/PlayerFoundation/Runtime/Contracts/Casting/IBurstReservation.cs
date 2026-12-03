using System;

namespace MochiGrove.PlayerFoundation.Runtime
{
    /// <summary>The effect owner holds a prepared lease for Magic's release.</summary>
    public interface IBurstReservation : IDisposable
    {
        void Activate();
    }
}
