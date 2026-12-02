using System.Collections.Generic;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.Agents.Tests.EditMode
{
    internal sealed class WildlifeTestTraceField : IAgentTraceField
    {
        private readonly Dictionary<string, AgentTrace> traces = new();
        public List<AgentTrace> Publications { get; } = new();

        public void Publish(in AgentTrace trace)
        {
            Publications.Add(trace);
            traces[trace.TraceId] = trace;
        }

        public bool TrySetCover(string traceId, float cover01, long tick)
        {
            if (!traces.TryGetValue(traceId, out var trace) || tick >= trace.ExpiresTick) return false;
            traces[traceId] = new AgentTrace(trace.TraceId, trace.KindId, trace.Location, trace.Source,
                trace.CreatedTick, trace.RefreshedTick, trace.ExpiresTick, trace.Channels, trace.Intensity,
                trace.RangeMeters, cover01);
            return true;
        }

        public bool TryRemove(string traceId, long tick) => traces.Remove(traceId);

        public void Collect(in AgentTraceQuery query, List<AgentTrace> destination)
        {
            int remaining = query.Limit;
            foreach (var trace in traces.Values)
            {
                var channels = trace.Channels & query.Channels;
                float distance = (trace.Location.Position - query.Center.Position).magnitude;
                if (trace.Location.RegionId != query.Center.RegionId ||
                    query.Tick < trace.RefreshedTick || query.Tick >= trace.ExpiresTick ||
                    channels == StimulusChannel.None || trace.Cover01 >= 1 ||
                    distance > query.RadiusMeters || distance > trace.RangeMeters) continue;
                if (remaining-- <= 0) return;
                destination.Add(new AgentTrace(trace.TraceId, trace.KindId, trace.Location, default,
                    trace.CreatedTick, trace.RefreshedTick, trace.ExpiresTick, channels, trace.Intensity,
                    trace.RangeMeters, trace.Cover01));
            }
        }

    }
}
