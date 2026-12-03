using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>Information owns trace publication and spatial queries for producers and Perception.</summary>
    public interface IAgentTraceField
    {
        void Publish(in AgentTrace trace);
        bool TrySetCover(string traceId, float cover01, long tick);
        bool TryRemove(string traceId, long tick);
        void Collect(in AgentTraceQuery query, List<AgentTrace> destination);

        /// <summary>Legacy producers without a checked publication path use Publish.</summary>
        bool TryPublish(in AgentTrace trace) =>
            throw new NotSupportedException("The legacy trace writer has no checked publication path.");

        /// <summary>Requires a trace field enrolled for lane-based candidate queries.</summary>
        void CollectCandidates(in AgentTraceQuery query, TraceQueryLane lane,
            List<AgentTraceCandidate> destination) =>
            throw new NotSupportedException("The legacy trace writer has no lane-based candidate query.");
    }
}
