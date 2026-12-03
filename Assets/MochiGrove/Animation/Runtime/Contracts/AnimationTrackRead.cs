using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Animation.Runtime.Contracts
{
    public readonly struct AnimationTrackRead
    {
        public readonly ActionExecutionId Execution;
        public readonly string ActionId;
        public readonly string SegmentId;
        public readonly string ClipId;
        public readonly double ClipSeconds;
        public AnimationTrackRead(ActionExecutionId execution, string actionId, string segmentId,
            string clipId, double clipSeconds) =>
            (Execution, ActionId, SegmentId, ClipId, ClipSeconds) =
            (execution, actionId, segmentId, clipId, clipSeconds);
    }
}
