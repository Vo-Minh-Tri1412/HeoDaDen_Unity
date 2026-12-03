using System.Collections.Generic;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.Audio.Tests.EditMode
{
    internal sealed class AcousticTestField : IAgentTraceField
    {
        public readonly AgentTraceField Field = new();
        public bool Accept = true;
        public int RejectPublishNumber;
        private int publishCount;

        public bool TryPublish(in AgentTrace trace) =>
            ++publishCount != RejectPublishNumber && Accept && Field.TryPublish(trace);
        public void Publish(in AgentTrace trace) => TryPublish(trace);
        public bool TryRemove(string id, long tick) => Field.TryRemove(id, tick);
        public bool TrySetCover(string id, float cover, long tick) => Field.TrySetCover(id, cover, tick);
        public void Collect(in AgentTraceQuery query, List<AgentTrace> destination) => Field.Collect(query, destination);
    }
}
