using System;
using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using MochiGrove.Environment.Runtime.Burst;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.WorldObjects.Burst;

namespace MochiGrove.Environment.Integration.Burst
{
    /// <summary>Bind the exposed radial samples to one material and reserve the matching MatterVolume writer.</summary>
    public sealed class BurstWaterPreparation
    {
        private readonly HashSet<MatterVolume> reserved = new();

        public AbilityFailure TryPrepare(IReadOnlyList<BurstHit> exposed, EnvironmentalMaterialDefinition material,
            double volumePerCast, Func<string, MatterVolume> resolve, out BurstWaterBatch batch)
        {
            batch = null;
            if (!material || !double.IsFinite(volumePerCast) || volumePerCast <= 0)
                return AbilityFailure.InvalidRequest;
            var samples = new List<BurstWaterSample>(exposed.Count);
            var volumes = new Dictionary<string, MatterVolume>(StringComparer.Ordinal);
            foreach (var hit in exposed)
            {
                if (string.IsNullOrWhiteSpace(hit.TargetId)) return AbilityFailure.InvalidRequest;
                var volume = resolve(hit.TargetId);
                if (!volume || volume.Material != material) continue;
                if (!volume.isActiveAndEnabled) return AbilityFailure.InvalidTrajectory;
                if (!volumes.TryAdd(hit.TargetId, volume)) return AbilityFailure.InvalidRequest;
                samples.Add(new BurstWaterSample(hit.TargetId, hit.Distance, hit.Weight, volume.Amount, volume.Capacity));
            }
            var plan = BurstWaterTransfer.Plan(samples, volumePerCast);
            return BurstWaterBatch.TryPrepare(plan, id => volumes[id], reserved, out batch);
        }
    }
}
