using System;

namespace MochiGrove.Agents.Runtime.Information.Burst
{
    /// <summary>Project only the moving phenomenon. Perception qualifies each observer independently.</summary>
    public sealed class BurstFlareTrace
    {
        private readonly IAgentTraceField field;
        private readonly AgentTraceDefinition definition;

        public BurstFlareTrace(IAgentTraceField field, AgentTraceDefinition definition)
        {
            this.field = field ?? throw new ArgumentNullException(nameof(field));
            if (!definition || string.IsNullOrWhiteSpace(definition.Id) ||
                definition.QueryLane != TraceQueryLane.LongRange || definition.Channels != StimulusChannel.Sight)
                throw new ArgumentException("Flare requires a LongRange Sight definition.", nameof(definition));
            this.definition = definition;
        }

        public bool TryProject(string traceId, in AgentWorldPoint location, long launchTick, long tick, long endTick,
            float range, float intensity, float cover01)
        {
            if (launchTick < 0 || tick < launchTick || tick >= endTick || !(range is >= 50 and <= 1000) ||
                !(intensity is > 0 and <= 1) || !(cover01 is >= 0 and <= 1)) return false;

            // The source stays anonymous even to a caller that reads the underlying Trace.
            return field.TryPublish(new AgentTrace(traceId, definition.Id, location, default, launchTick, tick,
                endTick, StimulusChannel.Sight, intensity, range, cover01));
        }
    }
}
