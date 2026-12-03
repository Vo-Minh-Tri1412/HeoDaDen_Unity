using System;

namespace MochiGrove.Agents.Runtime.EggCondition
{
    public sealed class EggScentProjection
    {
        private readonly IEggCondition condition;
        private readonly IEggCustody custody;
        private readonly IAgentTraceField traces;
        private readonly StealthTraceEmitter effects;

        public EggScentProjection(IEggCondition condition, IEggCustody custody, IAgentTraceField traces,
            StealthTraceEmitter effects)
        {
            this.condition = condition ?? throw new ArgumentNullException(nameof(condition));
            this.custody = custody ?? throw new ArgumentNullException(nameof(custody));
            this.traces = traces ?? throw new ArgumentNullException(nameof(traces));
            this.effects = effects ?? throw new ArgumentNullException(nameof(effects));
        }

        // createdTick is the stable trace's creation cursor, carried by the owner snapshot.
        public bool Refresh(Guid egg, string traceId, AgentTraceDefinition scent, EggDefinition eggProfile,
            long createdTick, long tick, double celsius, float exposure)
        {
            if (!condition.TryRead(egg, out var state)) return false;
            if (state.loss != EggLoss.None) return traces.TryRemove(traceId, tick);
            if (!custody.TryLocate(egg, out _, out var point, out _) || string.IsNullOrWhiteSpace(traceId) ||
                !TryIntensity(scent, eggProfile, celsius, exposure, state.fresh01, out float strength) ||
                tick < createdTick || createdTick < 0 || tick > long.MaxValue - scent.LifetimeTicks)
                return false;
            return traces.TryPublish(new AgentTrace(traceId, scent.Id, point, default, createdTick, tick,
                tick + scent.LifetimeTicks, scent.Channels, strength, scent.RangeMeters, 0));
        }

        public bool LeaveTrail(in EggMoved move, AgentTraceDefinition trail, float freshness, EggDefinition eggProfile,
            double celsius, float exposure) =>
            TryIntensity(trail, eggProfile, celsius, exposure, freshness, out float strength) &&
            effects.TryPublish(move.Receipt.Key, trail, default, move.Origin, strength, 0, move.Receipt.Tick);

        private static bool TryIntensity(AgentTraceDefinition trace, EggDefinition egg, double celsius,
            float exposure, float freshness, out float strength)
        {
            strength = 0;
            if (!trace || egg == null || !double.IsFinite(celsius) ||
                celsius < -273.15 || !(exposure >= 0 && exposure <= 1) || !(freshness >= 0 && freshness <= 1) ||
                trace.Channels != StimulusChannel.Scent || trace.LifetimeTicks <= 0 ||
                !float.IsFinite(trace.DefaultIntensity) || trace.DefaultIntensity < 0 ||
                !float.IsFinite(trace.RangeMeters) || trace.RangeMeters <= 0 ||
                string.IsNullOrWhiteSpace(trace.Id))
                return false;
            // The container modifies source strength once. Air and intervening materials belong to perception.
            strength = Math.Clamp((float)(freshness * (double)egg.Emission(celsius) * exposure * trace.DefaultIntensity), 0, 1);
            return true;
        }
    }
}
