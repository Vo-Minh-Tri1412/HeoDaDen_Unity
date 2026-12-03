using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Animation.Runtime.Contracts
{
    public interface IActionAnimation
    {
        BindResult Bind(in AnimationRequest request);
        bool Sync(in AnimationPhaseRead phase);
        bool Mark(in AnimationAnchorRead anchor);
        void SetCueDemand(in SubjectRef subject, bool enabled, long tick);
        void Advance(long throughTick, bool includeCosmeticCues, List<AnimationFact> destination);
        bool TrySample(in SubjectRef subject, double sampleTick, out AnimationTrackRead track);
    }
}
