using System;

namespace MochiGrove.Gameplay.Runtime.Contracts.Abilities
{
    /// <summary>The effect preparation owner holds a matter lease for the casting executor.</summary>
    public interface IMatterCastReservation : IDisposable
    {
        PreparedMatterQuote Quote { get; }
        void Activate();
    }
}
