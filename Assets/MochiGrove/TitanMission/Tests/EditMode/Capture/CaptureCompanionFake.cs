using MochiGrove.TitanMission.Runtime.Capture;

namespace MochiGrove.TitanMission.Tests.EditMode.Capture
{
    internal sealed class CaptureCompanionFake : ICaptureCompanionDecision
    {
        internal CaptureIntervention Decision { get; set; }
        internal CaptureState Seen { get; private set; }

        public CaptureIntervention Decide(in CaptureState state)
        {
            Seen = state;
            return Decision;
        }
    }
}
