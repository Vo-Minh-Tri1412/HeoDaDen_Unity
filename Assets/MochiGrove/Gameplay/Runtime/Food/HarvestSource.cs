using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Food
{
    public readonly struct HarvestSource
    {
        public readonly SubjectRef Body;
        public readonly string HarvestDefinitionId;
        public readonly ActionEffectKey DeathKey;
        public readonly long Tick;

        public HarvestSource(SubjectRef body, string definitionId, ActionEffectKey deathKey, long tick) =>
            (Body, HarvestDefinitionId, DeathKey, Tick) = (body, definitionId, deathKey, tick);
    }
}
