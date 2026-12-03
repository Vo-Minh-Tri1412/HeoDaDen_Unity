using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Animation.Runtime.Contracts
{
    public readonly struct AnimationRequest
    {
        public readonly string ActionId;
        public readonly ActionExecutionId Execution;
        public readonly AnimationRoleRead Driver;
        public readonly AnimationRoleRead? Partner;
        public readonly long BindTick;
        public readonly BindMode Mode;
        public AnimationRequest(string actionId, ActionExecutionId execution,
            AnimationRoleRead driver, AnimationRoleRead? partner, long bindTick, BindMode mode) =>
            (ActionId, Execution, Driver, Partner, BindTick, Mode) =
            (actionId, execution, driver, partner, bindTick, mode);
    }
}
