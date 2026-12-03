using MochiGrove.Agents.Runtime.Contracts.Companions;

namespace MochiGrove.Agents.Runtime.Companions
{
    public readonly struct CompanionProgress
    {
        public readonly CompanionRequest Request;
        public readonly CompanionPhase Phase;
        public readonly int StepIndex;
        public readonly long Execution, Tick;
        public readonly string ReasonId;

        public CompanionProgress(in CompanionRequest request, CompanionPhase phase, int stepIndex,
            long execution, long tick, string reasonId)
        {
            Request = request;
            Phase = phase;
            StepIndex = stepIndex;
            Execution = execution;
            Tick = tick;
            ReasonId = reasonId;
        }
    }
}
