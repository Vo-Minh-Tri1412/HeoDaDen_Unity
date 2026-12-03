using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    public sealed class PerceptionSnapshot
    {
        public const int CurrentVersion = 1;
        public int Version { get; }
        public long Tick { get; }
        public IReadOnlyList<PerceptionTrackSnapshot> Tracks { get; }
        public IReadOnlyList<(SubjectRef Observer, long Counter)> Counters { get; }
        public IReadOnlyList<(SubjectRef Observer, string TraceId, AgentEvidence First, TraceEstimate Latest)> Traces { get; }

        public PerceptionSnapshot(int version, long tick, IReadOnlyList<PerceptionTrackSnapshot> tracks,
            IReadOnlyList<(SubjectRef Observer, long Counter)> counters,
            IReadOnlyList<(SubjectRef Observer, string TraceId, AgentEvidence First, TraceEstimate Latest)> traces)
        {
            Version = version;
            Tick = tick;
            Tracks = AppraisalReadings.Copy(tracks);
            Counters = AppraisalReadings.Copy(counters);
            Traces = AppraisalReadings.Copy(traces);
        }
    }
}
