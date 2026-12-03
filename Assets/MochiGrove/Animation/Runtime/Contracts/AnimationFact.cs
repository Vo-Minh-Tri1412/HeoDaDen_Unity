using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Animation.Runtime.Contracts
{
    public readonly struct AnimationFact
    {
        public readonly FactKind Kind;
        public readonly string ActionId;
        public readonly ActionExecutionId Execution;
        public readonly SubjectRef Subject;
        public readonly int SourceSequence;
        public readonly VisualPhase Phase;
        public readonly string SegmentId;
        public readonly long Tick;
        public readonly string MarkerId;
        public readonly MarkerKind? Marker;
        public readonly long Occurrence;
        public AnimationFact(FactKind kind, string actionId, ActionExecutionId execution,
            SubjectRef subject, int sourceSequence,
            VisualPhase phase, string segmentId, long tick, string markerId, MarkerKind? marker, long occurrence) =>
            (Kind, ActionId, Execution, Subject, SourceSequence, Phase, SegmentId, Tick, MarkerId, Marker, Occurrence) =
            (kind, actionId, execution, subject, sourceSequence, phase, segmentId, tick, markerId, marker, occurrence);
    }
}
