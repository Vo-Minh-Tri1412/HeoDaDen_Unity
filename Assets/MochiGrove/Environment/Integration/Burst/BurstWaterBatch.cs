using System;
using System.Collections.Generic;
using MochiGrove.Environment.Runtime.Burst;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Environment.Integration.Burst
{
    /// <summary>Commit through the MatterVolume writer; present only the volumes it actually transfers.</summary>
    public sealed class BurstWaterBatch : IDisposable
    {
        private readonly MatterVolume donor;
        private readonly string sourceId;
        private readonly List<(MatterVolume Volume, float Amount, float Before, float Capacity, string Id)> targets;
        private readonly float before;
        private Action release;
        private bool closed;

        private BurstWaterBatch(string sourceId, MatterVolume donor,
            List<(MatterVolume Volume, float Amount, float Before, float Capacity, string Id)> targets, Action release)
        {
            this.donor = donor;
            this.sourceId = sourceId;
            this.targets = targets;
            this.release = release;
            before = donor ? donor.Amount : 0;
        }

        internal static AbilityFailure TryPrepare(BurstWaterTransfer plan, Func<string, MatterVolume> resolve,
            HashSet<MatterVolume> reserved, out BurstWaterBatch batch)
        {
            batch = null;
            var targets = new List<(MatterVolume Volume, float Amount, float Before, float Capacity, string Id)>(plan.Credits.Count);
            var donor = plan.Credits.Count > 0 ? resolve(plan.SourceId) : null;
            if (plan.Credits.Count > 0 && (!donor || !donor.isActiveAndEnabled)) return AbilityFailure.InvalidTrajectory;
            var seen = new HashSet<MatterVolume>();
            if (donor) seen.Add(donor);
            foreach (var credit in plan.Credits)
            {
                var target = resolve(credit.Id);
                if (!target || !target.isActiveAndEnabled || target == donor || target.Material != donor.Material ||
                    !seen.Add(target)) return AbilityFailure.InvalidTrajectory;
                targets.Add((target, (float)credit.CubicMetres, target.Amount, target.Capacity, credit.Id));
            }
            if (reserved.Overlaps(seen)) return AbilityFailure.Busy;
            reserved.UnionWith(seen);
            batch = new BurstWaterBatch(plan.SourceId, donor, targets, () => reserved.ExceptWith(seen));
            return AbilityFailure.None;
        }

        public bool CanCommit
        {
            get
            {
                if (closed) return false;
                if (targets.Count == 0) return true;
                if (!donor || !donor.isActiveAndEnabled || donor.Amount != before) return false;
                foreach (var target in targets)
                    if (!target.Volume || !target.Volume.isActiveAndEnabled || target.Volume.Amount != target.Before ||
                        donor.Material != target.Volume.Material || target.Volume.Capacity != target.Capacity ||
                        target.Volume.Amount >= target.Volume.Capacity)
                        return false;
                return true;
            }
        }

        public BurstWaterFact Commit(in ActionExecutionId execution)
        {
            if (!CanCommit) throw new InvalidOperationException("Water Burst lost readiness.");
            closed = true;
            var actual = new List<BurstWaterCredit>(targets.Count);
            foreach (var target in targets)
            {
                float amount = donor.TransferTo(target.Volume, target.Amount);
                if (amount > 0) actual.Add(new BurstWaterCredit(target.Id, amount));
            }
            return new BurstWaterFact(execution, sourceId, actual);
        }

        public void Dispose()
        {
            closed = true;
            var returnCapacity = release;
            release = null;
            returnCapacity?.Invoke();
        }
    }
}
