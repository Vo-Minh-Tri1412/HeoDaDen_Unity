using System;

namespace MochiGrove.Gameplay.Runtime.Food
{
    public readonly struct FoodAccess
    {
        public readonly Guid FoodInstanceId;
        public readonly string DietDefinitionId;
        public readonly long WorldRevision, AccessRevision;

        public FoodAccess(Guid foodInstanceId, string dietDefinitionId, long worldRevision, long accessRevision) =>
            (FoodInstanceId, DietDefinitionId, WorldRevision, AccessRevision) =
            (foodInstanceId, dietDefinitionId, worldRevision, accessRevision);
    }
}
