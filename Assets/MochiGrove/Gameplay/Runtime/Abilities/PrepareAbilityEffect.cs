using System;

namespace MochiGrove.Gameplay.Runtime.Abilities
{
    public delegate AbilityFailure PrepareAbilityEffect<T>(out T effect) where T : class, IDisposable;
}
