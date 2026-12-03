using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Food
{
    public readonly struct FoodCommitted
    {
        public readonly ActionEffectKey Key;
        public readonly FoodVerb Verb;
        public readonly SubjectRef Actor, Target;
        public readonly SubjectRef? Recipient;
        public readonly Guid FoodInstanceId;
        public readonly int YieldOrdinal;
        public readonly long Tick;

        public FoodCommitted(ActionEffectKey key, FoodVerb verb, SubjectRef actor, SubjectRef target,
            SubjectRef? recipient, Guid foodInstanceId, int yieldOrdinal, long tick) =>
            (Key, Verb, Actor, Target, Recipient, FoodInstanceId, YieldOrdinal, Tick) =
            (key, verb, actor, target, recipient, foodInstanceId, yieldOrdinal, tick);
    }
}
