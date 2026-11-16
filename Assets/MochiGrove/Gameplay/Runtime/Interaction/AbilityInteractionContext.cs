using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Physics;
using MochiGrove.Gameplay.Runtime.View;
using UnityEngine;
namespace MochiGrove.Gameplay.Runtime.Interaction
{
    public readonly struct AbilityInteractionContext
    {
        public AbilityExecutor Executor { get; }
        public InputModeRouter Input { get; }
        public ThirdPersonView View { get; }
        public ActorPhysicsQuery Query { get; }
        public Transform Muzzle { get; }
        public AbilityInteractionContext(AbilityExecutor executor, InputModeRouter input, ThirdPersonView view, ActorPhysicsQuery query, Transform muzzle)
        { Executor = executor; Input = input; View = view; Query = query; Muzzle = muzzle; }
    }
}
