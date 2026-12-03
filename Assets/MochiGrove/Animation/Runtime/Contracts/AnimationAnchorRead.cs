using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Animation.Runtime.Contracts
{
    public readonly struct AnimationAnchorRead
    {
        public readonly ActionExecutionId Execution;
        public readonly int Sequence;
        public readonly string MarkerId;
        public readonly long Tick;
        public AnimationAnchorRead(ActionExecutionId execution, int sequence, string markerId, long tick) =>
            (Execution, Sequence, MarkerId, Tick) = (execution, sequence, markerId, tick);
    }
}
