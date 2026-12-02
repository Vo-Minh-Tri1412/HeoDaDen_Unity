using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public interface IAgentTraceField
    {
        void Publish(in AgentTrace trace);
        bool TrySetCover(string traceId, float cover01, long tick);
        bool TryRemove(string traceId, long tick);
        void Collect(in AgentTraceQuery query, List<AgentTrace> destination);
    }
}
