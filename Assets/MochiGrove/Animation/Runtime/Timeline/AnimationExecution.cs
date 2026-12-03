using MochiGrove.Animation.Runtime.Contracts;

namespace MochiGrove.Animation.Runtime.Timeline
{
    internal sealed class AnimationExecution
    {
        internal AnimationRequest Request { get; }
        internal AnimationActionDefinition Definition { get; }
        internal AnimationVariant Variant { get; }
        internal AnimationPhaseRead Phase;
        internal AnimationSegment Segment;
        internal int Sequence = -1;
        internal long OwnerTick;
        internal long DriverCueThrough;
        internal long PartnerCueThrough;

        internal AnimationExecution(in AnimationRequest request, AnimationActionDefinition definition, AnimationVariant variant)
        {
            Request = request;
            Definition = definition;
            Variant = variant;
            OwnerTick = request.BindTick;
        }
    }
}
