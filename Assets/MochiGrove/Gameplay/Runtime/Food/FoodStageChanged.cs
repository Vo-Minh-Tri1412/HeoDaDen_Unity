using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Food
{
    public readonly struct FoodStageChanged
    {
        public readonly ActionEffectKey Key;
        public readonly FoodRead State;
        public readonly FoodStage Previous;
        public FoodStageChanged(ActionEffectKey key, in FoodRead state, FoodStage previous) =>
            (Key, State, Previous) = (key, state, previous);

        internal static int Compare(FoodStageChanged left, FoodStageChanged right)
        {
            int order = left.State.InstanceId.CompareTo(right.State.InstanceId);
            return order != 0 ? order : left.State.Stage.CompareTo(right.State.Stage);
        }
    }
}
