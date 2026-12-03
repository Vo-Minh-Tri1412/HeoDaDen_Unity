using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Food
{
    public interface IFoodActions
    {
        FoodResult RegisterDeath(in HarvestSource source);
        FoodResult Start(in FoodRequest request);
        void Cancel(in ActionExecutionId execution, long tick);
        void Step(long tick);
        bool TryRead(Guid instanceId, long tick, out FoodRead read);
        bool TryReceipt(in ActionEffectKey key, out FoodCommitted receipt);
        bool TryResult(in ActionExecutionId execution, out FoodResult result);

        event Action<FoodCommitted> Committed;
        event Action<FoodStageChanged> StageChanged;
        event Action<FoodTrace> Trace;
    }
}
