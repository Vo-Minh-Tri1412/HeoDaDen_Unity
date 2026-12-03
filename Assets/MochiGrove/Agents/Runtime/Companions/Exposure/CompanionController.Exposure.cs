using MochiGrove.Agents.Runtime.Companions.Exposure;
using MochiGrove.Agents.Runtime.Contracts.Companions;

namespace MochiGrove.Agents.Runtime.Companions
{
    public sealed partial class CompanionController
    {
        // The host calls this at the decision boundary before starting the emergency action.
        public bool TryEndWorkForExposure(in ExposureReaction reaction, long tick)
        {
            if (!reaction.EndsWork || reaction.Tick != tick || tick < lastStep || reaction.Notice.AttemptId != attempt ||
                reaction.Notice.Companion.InstanceId != companion.Value || reaction.Notice.Partner.InstanceId != partner.Value)
                return false;

            counteroffer = null;
            if (active is not CompanionRequest request || phase is CompanionPhase.Ended or CompanionPhase.Completed)
                return false;

            Interrupt(request, CompanionPhase.Ended, CompanionConstraint.None, tick);
            return true;
        }
    }
}
