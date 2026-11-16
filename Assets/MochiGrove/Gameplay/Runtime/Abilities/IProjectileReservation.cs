using System;

namespace MochiGrove.Gameplay.Runtime.Abilities
{
    public interface IProjectileReservation : IDisposable
    {
        bool Activate();
    }
}
