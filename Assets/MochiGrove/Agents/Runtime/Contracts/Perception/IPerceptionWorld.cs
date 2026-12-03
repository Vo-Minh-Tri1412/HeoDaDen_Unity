using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>The world sampler owns geometry and candidate sampling for Perception. Buffer contents are borrowed during the query.</summary>
    public interface IPerceptionWorld
    {
        SightStatus Sample(in SubjectRef observer, in SubjectRef subject, long tick, List<SightPoint> points,
            List<PerceivedSignal> candidateSignals, List<string> candidateDescriptionTags,
            out AgentWorldPoint observedPoint, out float motionGain, out bool sightSuppressed);
        bool TryReadTracePath(in SubjectRef observer, in AgentTraceCandidate candidate, long tick,
            out float channelGain01, out AgentWorldPoint estimate, out float uncertaintyMeters);
    }
}
