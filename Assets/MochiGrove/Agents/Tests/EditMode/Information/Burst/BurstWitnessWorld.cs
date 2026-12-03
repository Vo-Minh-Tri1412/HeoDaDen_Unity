using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Tests.EditMode.Information.Burst
{
    internal sealed class BurstWitnessWorld : IPerceptionWorld
    {
        public SightStatus Sample(in SubjectRef observer, in SubjectRef subject, long tick, List<SightPoint> points,
            List<PerceivedSignal> signals, List<string> tags, out AgentWorldPoint observedPoint, out float motionGain,
            out bool sightSuppressed)
        {
            observedPoint = default;
            motionGain = 0;
            sightSuppressed = false;
            return SightStatus.NotVisible;
        }

        public bool TryReadTracePath(in SubjectRef observer, in AgentTraceCandidate candidate, long tick,
            out float channelGain01, out AgentWorldPoint estimate, out float uncertaintyMeters)
        {
            var trace = candidate.Trace;
            channelGain01 = observer.InstanceId == "roof" || trace.Location.Position.y < 10 ? 0 : 1;
            estimate = trace.Location;
            uncertaintyMeters = 8;
            return observer.InstanceId != "unverified-proxy";
        }
    }
}
