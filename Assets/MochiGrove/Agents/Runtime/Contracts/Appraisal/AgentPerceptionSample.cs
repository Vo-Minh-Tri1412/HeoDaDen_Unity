using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>One observer's perception. Track IDs are local to a continuous encounter.</summary>
    public readonly struct AgentPerceptionSample
    {
        public AgentId Observer { get; }
        public AgentId RecognizedTarget { get; }
        public AgentWorldPoint PerceivedPosition { get; }
        public string TrackId { get; }
        public long SampleTick { get; }
        public long ExpiresTick { get; }
        public float Detection01 { get; }
        public StimulusChannel Channels { get; }
        public IReadOnlyList<PerceivedSignal> Signals { get; }

        public AgentPerceptionSample(AgentId observer, AgentId recognizedTarget, AgentWorldPoint perceivedPosition,
            string trackId, long sampleTick, long expiresTick, float detection01, StimulusChannel channels,
            IReadOnlyList<PerceivedSignal> signals)
        {
            Observer = observer;
            RecognizedTarget = recognizedTarget;
            PerceivedPosition = perceivedPosition;
            TrackId = trackId;
            SampleTick = sampleTick;
            ExpiresTick = expiresTick;
            Detection01 = detection01;
            Channels = channels;
            Signals = signals;
        }
    }
}
