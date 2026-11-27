using System;
using MochiGrove.Gameplay.Runtime.Abilities;

namespace MochiGrove.Gameplay.Tests.PlayMode
{
    public sealed class RecordingProjectileObserverFactory : IProjectileObserverFactory
    {
        public RecordingProjectileObserver Last;
        public Action DuringPreparation;
        public AbilityFailure Failure;
        public AbilityFailure TryPrepare(ProjectileRequest request, out IProjectileObserver observer)
        { Last = new RecordingProjectileObserver(); observer = Last; DuringPreparation?.Invoke(); return Failure; }
    }
}
