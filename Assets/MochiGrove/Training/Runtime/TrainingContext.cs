using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.View;
using MochiGrove.World.Runtime;
using UnityEngine;
namespace MochiGrove.Training.Runtime
{
    public sealed class TrainingContext
    {
        public TrainingDefinition Definition { get; }
        public WorldStreamer World { get; }
        public SimulationClock Clock { get; }
        public TimeOverrideService Time { get; }
        public InputModeRouter Input { get; }
        public ThirdPersonView View { get; }
        public Transform ContentRoot { get; }
        public int ActorId { get; }
        public IProjectileObserverFactory ProjectileObservers { get; }
        public TrainingContext(TrainingDefinition definition, WorldStreamer world, SimulationClock clock, TimeOverrideService time,
            InputModeRouter input, ThirdPersonView view, Transform root, int actorId, IProjectileObserverFactory projectileObservers = null)
        { Definition = definition; World = world; Clock = clock; Time = time; Input = input; View = view; ContentRoot = root; ActorId = actorId; ProjectileObservers = projectileObservers; }
    }
}
