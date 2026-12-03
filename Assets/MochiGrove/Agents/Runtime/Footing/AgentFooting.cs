using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Footing
{
    public sealed class AgentFooting : IAgentFooting
    {
        private readonly IFootingWorld world;
        private readonly List<FootingSample> samples;

        public AgentFooting(IFootingWorld world, int initialSampleCapacity)
        {
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            samples = new List<FootingSample>(initialSampleCapacity);
        }

        public StepSupport Probe(in SubjectRef actor, in AgentWorldPoint from, in AgentWorldPoint to,
            string gaitId, float supportedKg, long tick, out AgentWorldPoint supportedTo, out long worldRevision)
        {
            supportedTo = from;
            worldRevision = default;
            if (!float.IsFinite(supportedKg) || supportedKg <= 0 || tick < 0 ||
                !world.TryReadLimits(actor, gaitId, out var limits) || !limits.IsValid)
                return StepSupport.Unknown;

            samples.Clear();
            var status = world.Sweep(actor, from, to, gaitId, tick, samples, out var point, out var clearance,
                out worldRevision);
            if (status != StepSupport.Ready) return status;
            if (samples.Count == 0 || worldRevision < 0 || !float.IsFinite(clearance) || !IsPoint(point))
                return StepSupport.Unknown;
            if (clearance < limits.RequiredClearance) return StepSupport.Blocked;

            foreach (var sample in samples)
            {
                if (!(sample.LoadFraction > 0 && sample.LoadFraction <= 1) ||
                    !float.IsFinite(sample.CapacityKg) || sample.CapacityKg < 0 ||
                    !float.IsFinite(sample.SlopeDegrees) || sample.SlopeDegrees < 0 ||
                    !float.IsFinite(sample.WaterDepth) || sample.WaterDepth < 0)
                    return StepSupport.Unknown;

                if (sample.WaterDepth > limits.MaxWaterDepth || sample.SlopeDegrees > limits.MaxSlopeDegrees ||
                    (double)supportedKg * sample.LoadFraction * limits.DynamicLoadMultiplier > sample.CapacityKg)
                    return StepSupport.Blocked;
            }

            supportedTo = point;
            return StepSupport.Ready;
        }

        private static bool IsPoint(in AgentWorldPoint point) => !string.IsNullOrWhiteSpace(point.RegionId) &&
            float.IsFinite(point.Position.x) && float.IsFinite(point.Position.y) && float.IsFinite(point.Position.z);
    }
}
