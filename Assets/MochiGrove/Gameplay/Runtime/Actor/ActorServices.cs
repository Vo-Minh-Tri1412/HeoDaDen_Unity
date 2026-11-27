using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Movement;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.View;
using UnityEngine;
namespace MochiGrove.Gameplay.Runtime.Actor
{
    public readonly struct ActorServices
    {
        public int ActorId { get; }
        public SimulationClock Clock { get; }
        public TimeOverrideService Time { get; }
        public InputModeRouter Input { get; }
        public ThirdPersonView View { get; }
        public IMovementGate MovementGate { get; }
        public Transform ProjectileRoot { get; }
        public Transform StagingRoot { get; }
        public IProjectileObserverFactory ProjectileObservers { get; }
        public ActorServices(int id, SimulationClock clock, TimeOverrideService time, InputModeRouter input,
            ThirdPersonView view, IMovementGate movementGate, Transform projectiles, Transform staging, IProjectileObserverFactory projectileObservers = null)
        { ActorId = id; Clock = clock; Time = time; Input = input; View = view; MovementGate = movementGate;
            ProjectileRoot = projectiles; StagingRoot = staging; ProjectileObservers = projectileObservers; }
    }
}
