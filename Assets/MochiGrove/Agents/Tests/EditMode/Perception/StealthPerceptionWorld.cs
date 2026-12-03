using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Perception
{
    internal sealed class StealthPerceptionWorld : IPerceptionWorld
    {
        internal readonly List<SightPoint> Points = new();
        internal readonly List<PerceivedSignal> Signals = new();
        internal readonly List<string> Tags = new();
        internal AgentWorldPoint Point = new("region", new Vector3(3.1f, 0, 0));
        internal SightStatus Readiness = SightStatus.Visible;
        internal bool Masked;
        internal bool TracePathReady = true;
        internal float PathGain = 1;
        internal string BlindObserver;
        internal AgentTrace LastPathTrace;
        internal int SampleCount;

        public SightStatus Sample(in SubjectRef observer, in SubjectRef subject, long tick, List<SightPoint> points,
            List<PerceivedSignal> candidateSignals, List<string> candidateDescriptionTags,
            out AgentWorldPoint observedPoint, out float motionGain, out bool sightSuppressed)
        {
            SampleCount++;
            observedPoint = Point;
            motionGain = 1;
            sightSuppressed = Masked;
            if (observer.InstanceId == BlindObserver) return SightStatus.NotVisible;
            points.AddRange(Points);
            candidateSignals.AddRange(Signals);
            candidateDescriptionTags.AddRange(Tags);
            return Readiness;
        }

        public bool TryReadTracePath(in SubjectRef observer, in AgentTraceCandidate candidate, long tick,
            out float channelGain01, out AgentWorldPoint estimate, out float uncertaintyMeters)
        {
            LastPathTrace = candidate.Trace;
            channelGain01 = observer.InstanceId == BlindObserver ? PathGain * 0.5f : PathGain;
            estimate = candidate.Trace.Location;
            uncertaintyMeters = 0;
            return TracePathReady;
        }
    }
}
