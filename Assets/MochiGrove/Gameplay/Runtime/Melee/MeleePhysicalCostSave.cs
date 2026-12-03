using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    [Serializable]
    public sealed class MeleePhysicalCostSave
    {
        public string DriverId, RecipientId, EffectId;
        public int DriverGeneration, RecipientGeneration, Ordinal;
        public long ExecutionNumber;
        public float BaseCost;

        internal ActionEffectKey Key => new(
            new ActionExecutionId(new SubjectRef(SubjectKind.Agent, DriverId, DriverGeneration), ExecutionNumber),
            EffectId, Ordinal, string.IsNullOrEmpty(RecipientId) ? null :
                new SubjectRef(SubjectKind.Agent, RecipientId, RecipientGeneration));

        internal static MeleePhysicalCostSave Capture(in ActionEffectKey key, float baseCost) => new()
        {
            DriverId = key.Execution.Driver.InstanceId, DriverGeneration = key.Execution.Driver.Generation,
            RecipientId = key.Recipient?.InstanceId, RecipientGeneration = key.Recipient?.Generation ?? 0,
            EffectId = key.EffectId, Ordinal = key.Ordinal, ExecutionNumber = key.Execution.Number, BaseCost = baseCost
        };
    }
}
