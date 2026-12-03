using MochiGrove.Agents.Runtime.Contracts.Companions;

namespace MochiGrove.Agents.Runtime.Companions
{
    public sealed partial class CompanionController
    {
        public bool TryAgreeSignal(string requestId, int revision, in CompanionSignalAgreement agreement, long tick)
        {
            if (active is not CompanionRequest request || request.RequestId != requestId || request.Revision != revision ||
                phase != CompanionPhase.Working || !agreement.IsValid || tick < lastStep ||
                agreement.start < tick || agreement.end > request.ExpiresTick ||
                !world.TryRead(request, tick, out var reading) || !reading.Communicating)
                return false;
            signal = agreement;
            return true;
        }

        // evidenceTypeId comes from the authored flare trace definition.
        public bool TryReactToSignal(string traceId, string evidenceTypeId, in AgentEvidence observed,
            in PlanReading returnRoute, long tick, out CompanionSignalReaction reaction)
        {
            reaction = CompanionSignalReaction.Observe;
            if (!InformationReadings.HasId(traceId) || !InformationReadings.HasId(evidenceTypeId) ||
                observed.EvidenceTypeId != evidenceTypeId || !observed.Observer.Equals(companion) ||
                observed.RecognizedSubject.IsValid || observed.Channel != StimulusChannel.Sight ||
                observed.ObservedTick > tick || tick < lastStep ||
                tick >= observed.ExpiresTick || !InformationReadings.IsObservation(observed) || !traces.Add(traceId))
                return false;
            if (active is not CompanionRequest request || phase != CompanionPhase.Working ||
                !signal.IsValid || tick >= signal.end || !signal.Matches(observed))
                return true;

            var constraint = risk.Evaluate(returnRoute, affinity, true, false);
            if (constraint == CompanionConstraint.Threat || constraint == CompanionConstraint.Patrol)
            {
                reaction = CompanionSignalReaction.Shelter;
                Interrupt(request, CompanionPhase.Withdrawing, constraint, tick);
            }
            else if (constraint != CompanionConstraint.None)
                reaction = CompanionSignalReaction.WaitForRoute;
            else if (signal.keepPost)
                reaction = CompanionSignalReaction.HoldPost;
            else
            {
                reaction = CompanionSignalReaction.Return;
                Interrupt(request, CompanionPhase.Withdrawing, CompanionConstraint.None, tick);
            }
            return true;
        }
    }
}
