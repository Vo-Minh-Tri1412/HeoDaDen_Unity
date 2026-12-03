using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Animation.Runtime.Contracts
{
    public readonly struct AnimationPhaseRead
    {
        public readonly ActionExecutionId Execution;
        public readonly int Sequence;
        public readonly VisualPhase Phase;
        public readonly string SegmentId;
        public readonly long Tick;
        public readonly long StartTick;
        public readonly long? EndTick;
        public AnimationPhaseRead(ActionExecutionId execution, int sequence, VisualPhase phase,
            string segmentId, long tick, long startTick, long? endTick) =>
            (Execution, Sequence, Phase, SegmentId, Tick, StartTick, EndTick) =
            (execution, sequence, phase, segmentId, tick, startTick, endTick);
    }
}
